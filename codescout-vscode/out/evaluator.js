"use strict";
var __createBinding = (this && this.__createBinding) || (Object.create ? (function(o, m, k, k2) {
    if (k2 === undefined) k2 = k;
    var desc = Object.getOwnPropertyDescriptor(m, k);
    if (!desc || ("get" in desc ? !m.__esModule : desc.writable || desc.configurable)) {
      desc = { enumerable: true, get: function() { return m[k]; } };
    }
    Object.defineProperty(o, k2, desc);
}) : (function(o, m, k, k2) {
    if (k2 === undefined) k2 = k;
    o[k2] = m[k];
}));
var __setModuleDefault = (this && this.__setModuleDefault) || (Object.create ? (function(o, v) {
    Object.defineProperty(o, "default", { enumerable: true, value: v });
}) : function(o, v) {
    o["default"] = v;
});
var __importStar = (this && this.__importStar) || (function () {
    var ownKeys = function(o) {
        ownKeys = Object.getOwnPropertyNames || function (o) {
            var ar = [];
            for (var k in o) if (Object.prototype.hasOwnProperty.call(o, k)) ar[ar.length] = k;
            return ar;
        };
        return ownKeys(o);
    };
    return function (mod) {
        if (mod && mod.__esModule) return mod;
        var result = {};
        if (mod != null) for (var k = ownKeys(mod), i = 0; i < k.length; i++) if (k[i] !== "default") __createBinding(result, mod, k[i]);
        __setModuleDefault(result, mod);
        return result;
    };
})();
Object.defineProperty(exports, "__esModule", { value: true });
exports.InvariantEvaluator = void 0;
const vscode = __importStar(require("vscode"));
const http = __importStar(require("http"));
class InvariantEvaluator {
    constructor(serverUrl = 'http://localhost:5055') {
        this.serverUrl = serverUrl;
    }
    async evaluateDocument(document, baselineStore) {
        const text = document.getText();
        const config = vscode.workspace.getConfiguration('codescout');
        const customUrl = config.get('serverUrl') || this.serverUrl;
        // Default clean result (0 violations)
        const cleanResult = {
            activeRoute: '',
            hasViolation: false,
            violations: [],
            impactedServices: []
        };
        // If no baseline exists, or if endpoints dictionary is empty:
        // ZERO ERRORS on clean / existing projects!
        if (!baselineStore || !baselineStore.endpoints || Object.keys(baselineStore.endpoints).length === 0) {
            return cleanResult;
        }
        // Find C# class declaration in document
        const classMatch = text.match(/\bclass\s+([A-Za-z0-9_]+)\b/);
        if (!classMatch) {
            return cleanResult;
        }
        const className = classMatch[1];
        let baselineEndpoint = null;
        for (const route in baselineStore.endpoints) {
            const ep = baselineStore.endpoints[route];
            if (ep.dtoName && ep.dtoName.toLowerCase() === className.toLowerCase()) {
                baselineEndpoint = ep;
                break;
            }
        }
        // If this class is NOT tracked in this project's contracts.json:
        // Do NOT flag any errors or false positives!
        if (!baselineEndpoint) {
            return cleanResult;
        }
        // 1. Try Roslyn Server API first if available, passing the exact route
        try {
            const apiResult = await this.queryRoslynApi(customUrl, baselineEndpoint.route, text);
            if (apiResult) {
                return apiResult;
            }
        }
        catch {
            // Roslyn server offline, fall back to native offline parser
        }
        // 2. Offline Invariant Evaluation against the matching baseline endpoint
        return this.evaluateOffline(document, text, baselineEndpoint);
    }
    queryRoslynApi(url, route, codeText) {
        return new Promise((resolve) => {
            const payload = JSON.stringify({
                route: route,
                codeText: codeText
            });
            const parsed = new URL(`${url}/api/codescout/validate-draft`);
            const req = http.request({
                hostname: parsed.hostname,
                port: parsed.port,
                path: parsed.pathname,
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'Content-Length': Buffer.byteLength(payload)
                },
                timeout: 400
            }, (res) => {
                if (res.statusCode !== 200) {
                    return resolve(null);
                }
                let data = '';
                res.on('data', (chunk) => (data += chunk));
                res.on('end', () => {
                    try {
                        const json = JSON.parse(data);
                        resolve(json);
                    }
                    catch {
                        resolve(null);
                    }
                });
            });
            req.on('error', () => resolve(null));
            req.on('timeout', () => {
                req.destroy();
                resolve(null);
            });
            req.write(payload);
            req.end();
        });
    }
    evaluateOffline(document, text, baselineEndpoint) {
        const result = {
            activeRoute: baselineEndpoint.route,
            hasViolation: false,
            violations: [],
            impactedServices: []
        };
        const className = baselineEndpoint.dtoName;
        // Parse properties declared in current document: public <type> <name> { get; set; }
        const propRegex = /public\s+([A-Za-z0-9_<>?]+)\s+([A-Za-z0-9_]+)\s*\{\s*get;\s*set;\s*\}/g;
        const candidateProps = {};
        let match;
        while ((match = propRegex.exec(text)) !== null) {
            const pType = match[1];
            const pName = match[2];
            const pos = document.positionAt(match.index);
            candidateProps[pName] = { type: pType, line: pos.line + 1 };
        }
        // Compare against baseline properties
        for (const propName in baselineEndpoint.properties) {
            const baseProp = baselineEndpoint.properties[propName];
            // 1. Property Deletion / Renaming (CS-ERR-004)
            if (!candidateProps[propName]) {
                const affected = baselineEndpoint.impactedConsumers || [];
                affected.forEach((s) => {
                    if (!result.impactedServices.includes(s))
                        result.impactedServices.push(s);
                });
                result.hasViolation = true;
                result.violations.push({
                    ruleId: 'CS-ERR-004',
                    severity: 'Critical',
                    title: 'DTO Property Removal',
                    summary: `Property '${propName}' was deleted or renamed in '${className}'.`,
                    propertyName: propName,
                    line: baseProp.lineNumber || 1,
                    blastRadiusWarning: `Downstream consumers (${affected.join(', ')}) will encounter missing field errors.`,
                    remedy: `Retain '${propName}' and mark with [Obsolete] if retiring.`,
                    impactedConsumers: affected
                });
            }
            else {
                const candProp = candidateProps[propName];
                // 2. Property Mutation (CS-ERR-002)
                if (candProp.type !== baseProp.type) {
                    const affected = baselineEndpoint.impactedConsumers || [];
                    affected.forEach((s) => {
                        if (!result.impactedServices.includes(s))
                            result.impactedServices.push(s);
                    });
                    result.hasViolation = true;
                    result.violations.push({
                        ruleId: 'CS-ERR-002',
                        severity: 'Critical',
                        title: 'Property Type Mutation',
                        summary: `Property '${propName}' changed type from '${baseProp.type}' to '${candProp.type}'.`,
                        propertyName: propName,
                        line: candProp.line,
                        blastRadiusWarning: `Downstream consumers (${affected.join(', ')}) will crash with type deserialization mismatch.`,
                        remedy: `Preserve '${baseProp.type} ${propName}'. Create a new property name if a different type is needed.`,
                        impactedConsumers: affected
                    });
                }
            }
        }
        return result;
    }
}
exports.InvariantEvaluator = InvariantEvaluator;
//# sourceMappingURL=evaluator.js.map