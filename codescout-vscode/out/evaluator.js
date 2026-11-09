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
const fs = __importStar(require("fs"));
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
        // Extract C# class or record declaration in document
        const className = this.extractClassName(text);
        if (!className) {
            return cleanResult;
        }
        // Extract properties declared in current editor buffer
        const currentProperties = this.extractPropertiesFromText(text);
        // If the document has no properties at all, nothing to enforce
        if (Object.keys(currentProperties).length === 0) {
            return cleanResult;
        }
        // 1. Resolve baseline endpoint
        let baselineEndpoint = null;
        // Strategy A: Check baselineStore (contract.json)
        if (baselineStore && baselineStore.endpoints) {
            for (const route in baselineStore.endpoints) {
                const ep = baselineStore.endpoints[route];
                if (ep.dtoName && ep.dtoName.toLowerCase() === className.toLowerCase()) {
                    baselineEndpoint = ep;
                    break;
                }
            }
        }
        // Strategy B: If not in contract.json, check on-disk version of this file
        if (!baselineEndpoint && fs.existsSync(document.uri.fsPath)) {
            try {
                const diskText = fs.readFileSync(document.uri.fsPath, 'utf-8');
                const diskProperties = this.extractPropertiesFromText(diskText);
                if (Object.keys(diskProperties).length > 0) {
                    baselineEndpoint = {
                        route: `/api/${className.toLowerCase()}`,
                        httpMethod: 'POST',
                        serviceName: `${className}Service`,
                        controllerName: className,
                        actionName: 'Post',
                        dtoName: className,
                        returnType: 'IActionResult',
                        version: 'v1.0 (baseline)',
                        rawCode: diskText,
                        parameters: {},
                        properties: diskProperties,
                        impactedConsumers: [`${className}ConsumerModule`],
                        status: 'IN_SYNC'
                    };
                }
            }
            catch {
                // Ignore disk read errors
            }
        }
        // Strategy C: Session cache for newly typed classes
        if (!baselineEndpoint) {
            const cached = InvariantEvaluator.sessionBaselines.get(className);
            if (cached && Object.keys(cached).length > 0) {
                baselineEndpoint = {
                    route: `/api/${className.toLowerCase()}`,
                    httpMethod: 'POST',
                    serviceName: `${className}Service`,
                    controllerName: className,
                    actionName: 'Post',
                    dtoName: className,
                    returnType: 'IActionResult',
                    version: 'v1.0 (session)',
                    rawCode: text,
                    parameters: {},
                    properties: cached,
                    impactedConsumers: [`${className}ConsumerModule`],
                    status: 'IN_SYNC'
                };
            }
            else {
                // First time seeing this clean class: cache its properties as baseline
                InvariantEvaluator.sessionBaselines.set(className, currentProperties);
                return cleanResult;
            }
        }
        // 2. Try Roslyn Server API first if server is reachable
        try {
            const apiResult = await this.queryRoslynApi(customUrl, baselineEndpoint.route, text);
            if (apiResult && apiResult.violations && apiResult.violations.length > 0) {
                return apiResult;
            }
        }
        catch {
            // Roslyn server offline, proceed with high-precision offline evaluation
        }
        // 3. Offline Invariant Evaluation
        return this.evaluateOffline(document, text, baselineEndpoint, currentProperties);
    }
    extractClassName(text) {
        const classMatch = text.match(/\b(?:class|record)\s+([A-Za-z0-9_]+)\b/);
        return classMatch ? classMatch[1] : null;
    }
    extractPropertiesFromText(text) {
        const properties = {};
        const lines = text.split(/\r?\n/);
        for (let i = 0; i < lines.length; i++) {
            const line = lines[i];
            // Match C# property: public [modifiers] <Type> <Name> { ... } or => ...
            const propMatch = line.match(/^\s*public\s+(?:(?:virtual|override|required|new|readonly)\s+)*([A-Za-z0-9_<>?\[\], ]+?)\s+([A-Za-z0-9_]+)\s*(?:\{|=>)/);
            if (propMatch) {
                const pType = propMatch[1].trim();
                const pName = propMatch[2].trim();
                // Exclude method calls or constructors with parentheses
                if (!line.includes(`(${pName}`) && !line.includes(`${pName}(`)) {
                    properties[pName] = {
                        name: pName,
                        type: pType,
                        isNullable: pType.includes('?'),
                        lineNumber: i + 1
                    };
                }
            }
        }
        return properties;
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
    evaluateOffline(document, text, baselineEndpoint, candidateProps) {
        const result = {
            activeRoute: baselineEndpoint.route,
            hasViolation: false,
            violations: [],
            impactedServices: []
        };
        const className = baselineEndpoint.dtoName;
        const affectedConsumers = baselineEndpoint.impactedConsumers && baselineEndpoint.impactedConsumers.length > 0
            ? baselineEndpoint.impactedConsumers
            : [`${className}ClientConsumer`];
        // Compare candidate properties against baseline properties
        for (const propName in baselineEndpoint.properties) {
            const baseProp = baselineEndpoint.properties[propName];
            // 1. Property Deletion or Renaming (CS-ERR-004)
            if (!candidateProps[propName]) {
                affectedConsumers.forEach((s) => {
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
                    blastRadiusWarning: `Downstream consumers (${affectedConsumers.join(', ')}) will encounter missing field errors.`,
                    remedy: `Retain '${propName}' and mark with [Obsolete] if retiring.`,
                    impactedConsumers: affectedConsumers
                });
            }
            else {
                const candProp = candidateProps[propName];
                // 2. Property Type Mutation (CS-ERR-002)
                if (candProp.type !== baseProp.type) {
                    affectedConsumers.forEach((s) => {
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
                        line: candProp.lineNumber,
                        blastRadiusWarning: `Downstream consumers (${affectedConsumers.join(', ')}) will crash with type deserialization mismatch.`,
                        remedy: `Preserve '${baseProp.type} ${propName}'. Create a new property name if a different type is needed.`,
                        impactedConsumers: affectedConsumers
                    });
                }
            }
        }
        return result;
    }
}
exports.InvariantEvaluator = InvariantEvaluator;
// Session memory cache to track baseline when editing untracked/dirty files
InvariantEvaluator.sessionBaselines = new Map();
//# sourceMappingURL=evaluator.js.map