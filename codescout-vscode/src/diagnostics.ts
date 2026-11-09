import * as vscode from 'vscode';
import { InvariantEvaluator } from './evaluator';
import { ContractStoreManager } from './contractStore';
import { ValidationResult } from './types';

export class DiagnosticsManager {
    private collection: vscode.DiagnosticCollection;
    private evaluator: InvariantEvaluator;
    private storeManager: ContractStoreManager;
    private latestResults = new Map<string, ValidationResult>();

    constructor(storeManager: ContractStoreManager) {
        this.storeManager = storeManager;
        this.collection = vscode.languages.createDiagnosticCollection('codescout');
        this.evaluator = new InvariantEvaluator();
    }

    public async updateDiagnostics(document: vscode.TextDocument): Promise<ValidationResult | null> {
        const isCSharp = document.languageId === 'csharp' || document.fileName.toLowerCase().endsWith('.cs');
        if (!isCSharp) {
            return null;
        }

        // Dynamically resolve contracts.json relative to active document if needed
        this.storeManager.discoverContractsFile(document.uri);
        const store = this.storeManager.getStore();
        const result = await this.evaluator.evaluateDocument(document, store);
        this.latestResults.set(document.uri.toString(), result);

        const diagnostics: vscode.Diagnostic[] = [];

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

    public getLatestResult(uri: vscode.Uri): ValidationResult | undefined {
        return this.latestResults.get(uri.toString());
    }

    public clear(uri: vscode.Uri) {
        this.collection.delete(uri);
        this.latestResults.delete(uri.toString());
    }

    public dispose() {
        this.collection.dispose();
    }
}
