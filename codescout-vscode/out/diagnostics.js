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
exports.DiagnosticsManager = void 0;
const vscode = __importStar(require("vscode"));
const evaluator_1 = require("./evaluator");
class DiagnosticsManager {
    constructor(storeManager) {
        this.latestResults = new Map();
        this.storeManager = storeManager;
        this.collection = vscode.languages.createDiagnosticCollection('codescout');
        this.evaluator = new evaluator_1.InvariantEvaluator();
    }
    async updateDiagnostics(document) {
        const isCSharp = document.languageId === 'csharp' || document.fileName.toLowerCase().endsWith('.cs');
        if (!isCSharp) {
            return null;
        }
        // Dynamically resolve contracts.json relative to active document if needed
        this.storeManager.discoverContractsFile(document.uri);
        const store = this.storeManager.getStore();
        const result = await this.evaluator.evaluateDocument(document, store);
        this.latestResults.set(document.uri.toString(), result);
        const diagnostics = [];
        if (result.hasViolation) {
            for (const v of result.violations) {
                const lineIndex = Math.max(0, (v.line || 1) - 1);
                const line = document.lineAt(Math.min(lineIndex, document.lineCount - 1));
                const range = line.range;
                const message = `[CodeScout ${v.ruleId}] ${v.title}: ${v.summary}\n💥 Blast Radius: ${v.blastRadiusWarning}\n💡 Remedy: ${v.remedy}`;
                const diag = new vscode.Diagnostic(range, message, vscode.DiagnosticSeverity.Error);
                diag.source = 'CodeScout Sentinel';
                diag.code = v.ruleId;
                diagnostics.push(diag);
            }
        }
        this.collection.set(document.uri, diagnostics);
        return result;
    }
    getLatestResult(uri) {
        return this.latestResults.get(uri.toString());
    }
    clear(uri) {
        this.collection.delete(uri);
        this.latestResults.delete(uri.toString());
    }
    dispose() {
        this.collection.dispose();
    }
}
exports.DiagnosticsManager = DiagnosticsManager;
//# sourceMappingURL=diagnostics.js.map