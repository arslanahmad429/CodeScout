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
exports.SaveInterceptor = void 0;
const vscode = __importStar(require("vscode"));
class SaveInterceptor {
    constructor(diagnostics, storeManager) {
        this.diagnostics = diagnostics;
        this.storeManager = storeManager;
    }
    register(context) {
        // 1. Hook into document will-save event
        context.subscriptions.push(vscode.workspace.onWillSaveTextDocument(async (event) => {
            if (event.document.languageId !== 'csharp')
                return;
            const config = vscode.workspace.getConfiguration('codescout');
            if (!config.get('interceptOnSave', true))
                return;
            const latest = this.diagnostics.getLatestResult(event.document.uri);
            if (latest && latest.hasViolation) {
                // Show non-blocking modal dialog to the developer
                const v = latest.violations[0];
                const consumers = latest.impactedServices.join(', ');
                const choice = await vscode.window.showWarningMessage(`[CodeScout] Invariant Breach Intercepted! ${v.summary}\nBlast Radius: ${consumers}`, { modal: true }, 'Force Accept & Update Baseline (Ctrl+Alt+S)', 'Revert to Safe Baseline', 'Cancel');
                if (choice === 'Force Accept & Update Baseline (Ctrl+Alt+S)') {
                    this.forceAcceptBaseline(event.document);
                }
                else if (choice === 'Revert to Safe Baseline') {
                    this.revertToBaseline(event.document);
                }
            }
        }));
        // 2. Command: Force Accept & Update Baseline (Ctrl+Alt+S)
        context.subscriptions.push(vscode.commands.registerCommand('codescout.forceAcceptBaseline', async () => {
            const editor = vscode.window.activeTextEditor;
            if (!editor || editor.document.languageId !== 'csharp') {
                vscode.window.showInformationMessage('CodeScout: Open an active C# contract file to promote baseline.');
                return;
            }
            await this.forceAcceptBaseline(editor.document);
        }));
        // 3. Command: Revert to Safe Baseline (Ctrl+Alt+R)
        context.subscriptions.push(vscode.commands.registerCommand('codescout.revertBaseline', async () => {
            const editor = vscode.window.activeTextEditor;
            if (!editor || editor.document.languageId !== 'csharp')
                return;
            await this.revertToBaseline(editor.document);
        }));
    }
    async forceAcceptBaseline(document) {
        const text = document.getText();
        const classMatch = text.match(/\bclass\s+([A-Za-z0-9_]+)\b/);
        if (!classMatch) {
            vscode.window.showErrorMessage('CodeScout: Could not locate DTO/Model class name in document.');
            return;
        }
        const className = classMatch[1];
        const store = this.storeManager.getStore();
        if (!store) {
            vscode.window.showErrorMessage('CodeScout: No .codescout/contracts.json baseline found in workspace.');
            return;
        }
        let targetRoute = `/api/${className.toLowerCase()}`;
        let isNew = true;
        for (const r in store.endpoints) {
            if (store.endpoints[r].dtoName && store.endpoints[r].dtoName.toLowerCase() === className.toLowerCase()) {
                targetRoute = r;
                isNew = false;
                break;
            }
        }
        // Extract properties from active document
        const propRegex = /public\s+([A-Za-z0-9_<>?]+)\s+([A-Za-z0-9_]+)\s*\{\s*get;\s*set;\s*\}/g;
        const newProperties = {};
        let match;
        while ((match = propRegex.exec(text)) !== null) {
            const pType = match[1];
            const pName = match[2];
            const pos = document.positionAt(match.index);
            newProperties[pName] = {
                name: pName,
                type: pType,
                isNullable: pType.includes('?'),
                lineNumber: pos.line + 1
            };
        }
        const updatedContract = {
            route: targetRoute,
            dtoName: className,
            serviceName: className,
            httpMethod: 'POST',
            rawCode: text,
            properties: newProperties,
            impactedConsumers: store.endpoints[targetRoute]?.impactedConsumers || []
        };
        const success = this.storeManager.promoteContract(targetRoute, updatedContract, !isNew);
        if (success) {
            if (isNew) {
                vscode.window.showInformationMessage(`🛡️ CodeScout: New contract baseline recorded for '${className}' (${targetRoute}) in .codescout/contracts.json.`);
            }
            else {
                vscode.window.showInformationMessage(`🚀 CodeScout: Contract promoted to new baseline version! .codescout/contracts.json updated.`);
            }
            // Re-run diagnostics to clear warnings
            await this.diagnostics.updateDiagnostics(document);
        }
        else {
            vscode.window.showErrorMessage('CodeScout: Failed to update .codescout/contracts.json.');
        }
    }
    async revertToBaseline(document) {
        const text = document.getText();
        const classMatch = text.match(/\bclass\s+([A-Za-z0-9_]+)\b/);
        if (!classMatch)
            return;
        const className = classMatch[1];
        const contract = this.storeManager.getContractForDto(className);
        if (!contract || !contract.rawCode) {
            vscode.window.showWarningMessage(`CodeScout: No saved baseline snapshot found for '${className}'.`);
            return;
        }
        const edit = new vscode.WorkspaceEdit();
        const fullRange = new vscode.Range(document.positionAt(0), document.positionAt(document.getText().length));
        edit.replace(document.uri, fullRange, contract.rawCode);
        await vscode.workspace.applyEdit(edit);
        await this.diagnostics.updateDiagnostics(document);
        vscode.window.showInformationMessage(`🛡️ CodeScout: Reverted '${className}' to approved baseline (${contract.version}).`);
    }
}
exports.SaveInterceptor = SaveInterceptor;
//# sourceMappingURL=saveInterceptor.js.map