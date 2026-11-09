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
const fs = __importStar(require("fs"));
const path = __importStar(require("path"));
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
        // Extract C# class, record, or fallback to file name
        const className = this.extractClassName(text, document.fileName);
        if (!className) {
            return cleanResult;
        }
        // Extract members (both properties and variables/fields) in current editor buffer
        const currentMembers = this.extractMembersFromText(text);
        // If the document has no members at all, nothing to enforce
        if (Object.keys(currentMembers).length === 0) {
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
        // Strategy B: If not in contract.json, check on-disk saved version of this file
        if (!baselineEndpoint && fs.existsSync(document.uri.fsPath)) {
            try {
                const diskText = fs.readFileSync(document.uri.fsPath, 'utf-8');
                const diskMembers = this.extractMembersFromText(diskText);
                if (Object.keys(diskMembers).length > 0) {
                    baselineEndpoint = {
                        route: `/api/${className.toLowerCase()}`,
                        httpMethod: 'POST',
                        serviceName: `${className}Service`,
                        controllerName: className,
                        actionName: 'Post',
                        dtoName: className,
                        returnType: 'IActionResult',
                        version: 'v1.0 (disk)',
                        rawCode: diskText,
                        parameters: {},
                        properties: diskMembers,
                        impactedConsumers: [`${className}ConsumerModule`],
                        status: 'IN_SYNC'
                    };
                }
            }
            catch {
                // Ignore disk read errors
            }
        }
        // Strategy C: Session cache for newly typed files/classes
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
                // First time seeing this clean file: cache its members as session baseline
                InvariantEvaluator.sessionBaselines.set(className, currentMembers);
                return cleanResult;
            }
        }
        // 2. High-Precision Offline Invariant Evaluation
        return this.evaluateOffline(document, text, baselineEndpoint, currentMembers);
    }
    extractClassName(text, filePath) {
        const classMatch = text.match(/\b(?:class|record|struct|interface)\s+([A-Za-z0-9_]+)\b/);
        if (classMatch) {
            return classMatch[1];
        }
        if (filePath) {
            return path.basename(filePath, '.cs');
        }
        return null;
    }
    /**
     * Extracts all member variables, fields, and properties from C# source text.
     * Captures:
     * - Properties: public int Age { get; set; }, string Name => "...", etc.
     * - Fields / Variables: private int id;, public string name;, int count = 0;, string connectionString = ...;
     */
    extractMembersFromText(text) {
        const members = {};
        const lines = text.split(/\r?\n/);
        const keywords = new Set([
            'return', 'throw', 'using', 'namespace', 'class', 'struct', 'interface', 'enum',
            'record', 'if', 'else', 'while', 'for', 'foreach', 'switch', 'case', 'break',
            'continue', 'default', 'new', 'public', 'private', 'protected', 'internal',
            'static', 'void', 'async', 'await', 'get', 'set', 'init', 'true', 'false', 'null'
        ]);
        for (let i = 0; i < lines.length; i++) {
            const line = lines[i].trim();
            if (!line || line.startsWith('//') || line.startsWith('/*') || line.startsWith('*')) {
                continue;
            }
            // 1. Property: [access] [mods] <Type> <Name> { ... } or => ...
            const propMatch = line.match(/^(?:public|private|protected|internal)?\s*(?:(?:virtual|override|required|new|readonly|static)\s+)*([A-Za-z0-9_<>?\[\], ]+?)\s+([A-Za-z0-9_]+)\s*(?:\{|=>)/);
            if (propMatch) {
                const pType = propMatch[1].trim();
                const pName = propMatch[2].trim();
                if (!keywords.has(pType.toLowerCase()) && !keywords.has(pName.toLowerCase()) && !line.includes(`(${pName}`) && !line.includes(`${pName}(`)) {
                    members[pName] = {
                        name: pName,
                        type: pType,
                        isNullable: pType.includes('?'),
                        lineNumber: i + 1
                    };
                    continue;
                }
            }
            // 2. Field / Variable: [access] [mods] <Type> <Name> [= ...]; or ;
            const varMatch = line.match(/^(?:public|private|protected|internal)?\s*(?:(?:readonly|static|volatile|const)\s+)*([A-Za-z0-9_<>?\[\]]+)\s+([A-Za-z0-9_]+)\s*(?:=[\s\S]*?;|;)/);
            if (varMatch) {
                const vType = varMatch[1].trim();
                const vName = varMatch[2].trim();
                if (!keywords.has(vType.toLowerCase()) && !keywords.has(vName.toLowerCase()) && !line.includes(`(${vName}`) && !line.includes(`${vName}(`)) {
                    members[vName] = {
                        name: vName,
                        type: vType,
                        isNullable: vType.includes('?'),
                        lineNumber: i + 1
                    };
                }
            }
        }
        return members;
    }
    evaluateOffline(document, text, baselineEndpoint, candidateMembers) {
        const result = {
            activeRoute: baselineEndpoint.route,
            hasViolation: false,
            violations: [],
            impactedServices: []
        };
        const className = baselineEndpoint.dtoName;
        const affectedConsumers = baselineEndpoint.impactedConsumers && baselineEndpoint.impactedConsumers.length > 0
            ? baselineEndpoint.impactedConsumers
            : [`${className}ConsumerModule`];
        // Compare candidate members against baseline members
        for (const memberName in baselineEndpoint.properties) {
            const baseMember = baselineEndpoint.properties[memberName];
            // 1. Variable or Property Deletion / Renaming (CS-ERR-004)
            if (!candidateMembers[memberName]) {
                affectedConsumers.forEach((s) => {
                    if (!result.impactedServices.includes(s))
                        result.impactedServices.push(s);
                });
                result.hasViolation = true;
                result.violations.push({
                    ruleId: 'CS-ERR-004',
                    severity: 'Critical',
                    title: 'Variable/Field Renamed or Removed',
                    summary: `Symbol '${memberName}' (${baseMember.type}) was deleted or renamed in '${className}'.`,
                    propertyName: memberName,
                    line: baseMember.lineNumber || 1,
                    blastRadiusWarning: `Downstream consumers and callers (${affectedConsumers.join(', ')}) expecting '${memberName}' will fail.`,
                    remedy: `Preserve '${baseMember.type} ${memberName}'. If renaming, add an alias or synchronize references.`,
                    impactedConsumers: affectedConsumers
                });
            }
            else {
                const candMember = candidateMembers[memberName];
                // 2. Variable or Property Type Mutation (CS-ERR-002)
                if (candMember.type !== baseMember.type) {
                    affectedConsumers.forEach((s) => {
                        if (!result.impactedServices.includes(s))
                            result.impactedServices.push(s);
                    });
                    result.hasViolation = true;
                    result.violations.push({
                        ruleId: 'CS-ERR-002',
                        severity: 'Critical',
                        title: 'Variable/Field Type Mutation',
                        summary: `Symbol '${memberName}' changed type from '${baseMember.type}' to '${candMember.type}'.`,
                        propertyName: memberName,
                        line: candMember.lineNumber,
                        blastRadiusWarning: `Downstream modules (${affectedConsumers.join(', ')}) will crash with type mismatch errors.`,
                        remedy: `Preserve '${baseMember.type} ${memberName}'. Declare a separate variable if a different type is required.`,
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