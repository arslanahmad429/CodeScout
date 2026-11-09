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
const fs = __importStar(require("fs"));
const path = __importStar(require("path"));
class SaveInterceptor {
    constructor(diagnostics, storeManager) {
        this.diagnostics = diagnostics;
        this.storeManager = storeManager;
    }
    register(context) {
        // 1. Hook into document will-save event
        context.subscriptions.push(vscode.workspace.onWillSaveTextDocument(async (event) => {
            const isCSharp = event.document.languageId === 'csharp' || event.document.fileName.toLowerCase().endsWith('.cs');
            if (!isCSharp)
                return;
            const config = vscode.workspace.getConfiguration('codescout');
            if (!config.get('interceptOnSave', true))
                return;
            // Ensure latest diagnostics are calculated
            const latest = await this.diagnostics.updateDiagnostics(event.document);
            if (latest && latest.hasViolation) {
                // Show modal intercept dialog to the developer
                const v = latest.violations[0];
                const consumers = latest.impactedServices.join(', ');
                const choice = await vscode.window.showWarningMessage(`💥 [CodeScout] Invariant Breach Intercepted!\nRule: ${v.ruleId} - ${v.title}\n${v.summary}\nBlast Radius: ${consumers}`, { modal: true }, 'Force Accept & Update Baseline (Ctrl+Alt+S)', 'Revert to Safe Baseline', 'Cancel');
                if (choice === 'Force Accept & Update Baseline (Ctrl+Alt+S)') {
                    await this.forceAcceptBaseline(event.document);
                }
                else if (choice === 'Revert to Safe Baseline') {
                    await this.revertToBaseline(event.document);
                }
            }
            else {
                // Clean save: automatically synchronize contract.json baseline
                await this.syncCleanBaseline(event.document);
            }
        }));
        // 2. Command: Force Accept & Update Baseline (Ctrl+Alt+S)
        context.subscriptions.push(vscode.commands.registerCommand('codescout.forceAcceptBaseline', async () => {
            const editor = vscode.window.activeTextEditor;
            if (!editor)
                return;
            const isCSharp = editor.document.languageId === 'csharp' || editor.document.fileName.toLowerCase().endsWith('.cs');
            if (!isCSharp) {
                vscode.window.showInformationMessage('CodeScout: Open an active C# file to promote baseline.');
                return;
            }
            await this.forceAcceptBaseline(editor.document);
        }));
        // 3. Command: Revert to Safe Baseline (Ctrl+Alt+R)
        context.subscriptions.push(vscode.commands.registerCommand('codescout.revertBaseline', async () => {
            const editor = vscode.window.activeTextEditor;
            if (!editor)
                return;
            const isCSharp = editor.document.languageId === 'csharp' || editor.document.fileName.toLowerCase().endsWith('.cs');
            if (!isCSharp)
                return;
            await this.revertToBaseline(editor.document);
        }));
    }
    async syncCleanBaseline(document) {
        const text = document.getText();
        const classMatch = text.match(/\b(?:class|record|struct|interface)\s+([A-Za-z0-9_]+)\b/);
        const className = classMatch ? classMatch[1] : path.basename(document.fileName, '.cs');
        if (!className || ['AssemblyInfo', 'ApplicationDbContext', 'ErrorViewModel'].includes(className))
            return;
        const store = this.storeManager.getStore();
        if (!store)
            return;
        const route = `/api/${className.toLowerCase()}`;
        const existing = store.endpoints[route];
        const newMembers = this.extractMembers(text);
        if (Object.keys(newMembers).length === 0)
            return;
        const updatedContract = {
            route: route,
            dtoName: className,
            serviceName: `${className}Service`,
            controllerName: className,
            actionName: 'Post',
            httpMethod: 'POST',
            rawCode: text,
            properties: newMembers,
            impactedConsumers: existing?.impactedConsumers || [`${className}ConsumerModule`],
            status: 'IN_SYNC'
        };
        this.storeManager.promoteContract(route, updatedContract, false);
    }
    async forceAcceptBaseline(document) {
        const text = document.getText();
        const classMatch = text.match(/\b(?:class|record|struct|interface)\s+([A-Za-z0-9_]+)\b/);
        const className = classMatch ? classMatch[1] : path.basename(document.fileName, '.cs');
        if (!className) {
            vscode.window.showErrorMessage('CodeScout: Could not locate class or filename in document.');
            return;
        }
        const store = this.storeManager.getStore();
        if (!store) {
            vscode.window.showErrorMessage('CodeScout: No .codescout/contract.json baseline found in workspace.');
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
        const newMembers = this.extractMembers(text);
        const updatedContract = {
            route: targetRoute,
            dtoName: className,
            serviceName: `${className}Service`,
            controllerName: className,
            actionName: 'Post',
            httpMethod: 'POST',
            rawCode: text,
            properties: newMembers,
            impactedConsumers: store.endpoints[targetRoute]?.impactedConsumers || [`${className}ConsumerModule`]
        };
        const success = this.storeManager.promoteContract(targetRoute, updatedContract, !isNew);
        if (success) {
            if (isNew) {
                vscode.window.showInformationMessage(`🛡️ CodeScout: New contract baseline recorded for '${className}' (${targetRoute}) in .codescout/contract.json.`);
            }
            else {
                vscode.window.showInformationMessage(`🚀 CodeScout: Contract promoted to new baseline version! .codescout/contract.json updated.`);
            }
            // Re-run diagnostics to clear warnings
            await this.diagnostics.updateDiagnostics(document);
        }
        else {
            vscode.window.showErrorMessage('CodeScout: Failed to update .codescout/contract.json.');
        }
    }
    async revertToBaseline(document) {
        const text = document.getText();
        const classMatch = text.match(/\b(?:class|record|struct|interface)\s+([A-Za-z0-9_]+)\b/);
        const className = classMatch ? classMatch[1] : path.basename(document.fileName, '.cs');
        if (!className)
            return;
        const contract = this.storeManager.getContractForDto(className);
        let safeCode = null;
        let versionLabel = 'baseline';
        if (contract && contract.rawCode) {
            safeCode = contract.rawCode;
            versionLabel = contract.version;
        }
        else if (fs.existsSync(document.uri.fsPath)) {
            try {
                safeCode = fs.readFileSync(document.uri.fsPath, 'utf-8');
                versionLabel = 'on-disk version';
            }
            catch {
                // Ignore read error
            }
        }
        if (!safeCode) {
            vscode.window.showWarningMessage(`CodeScout: No saved baseline snapshot found for '${className}'.`);
            return;
        }
        const edit = new vscode.WorkspaceEdit();
        const fullRange = new vscode.Range(document.positionAt(0), document.positionAt(document.getText().length));
        edit.replace(document.uri, fullRange, safeCode);
        await vscode.workspace.applyEdit(edit);
        await this.diagnostics.updateDiagnostics(document);
        vscode.window.showInformationMessage(`🛡️ CodeScout: Reverted '${className}' to approved baseline (${versionLabel}).`);
    }
    extractMembers(text) {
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
}
exports.SaveInterceptor = SaveInterceptor;
//# sourceMappingURL=saveInterceptor.js.map