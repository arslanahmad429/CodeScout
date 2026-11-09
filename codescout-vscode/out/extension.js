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
exports.activate = activate;
exports.deactivate = deactivate;
const vscode = __importStar(require("vscode"));
const path = __importStar(require("path"));
const fs = __importStar(require("fs"));
const contractStore_1 = require("./contractStore");
const diagnostics_1 = require("./diagnostics");
const statusBar_1 = require("./statusBar");
const saveInterceptor_1 = require("./saveInterceptor");
const treeProvider_1 = require("./treeProvider");
const codeActions_1 = require("./codeActions");
const projectInitializer_1 = require("./projectInitializer");
function activate(context) {
    console.log('[CodeScout] Sentinel Extension activated.');
    // 1. Auto-check and initialize .codescout in all active workspace folders if missing
    if (vscode.workspace.workspaceFolders && vscode.workspace.workspaceFolders.length > 0) {
        for (const folder of vscode.workspace.workspaceFolders) {
            const scoutDir = path.join(folder.uri.fsPath, '.codescout');
            if (!fs.existsSync(scoutDir)) {
                projectInitializer_1.ProjectInitializer.initializeProject(folder.uri.fsPath);
            }
        }
    }
    const storeManager = new contractStore_1.ContractStoreManager();
    const diagnosticsManager = new diagnostics_1.DiagnosticsManager(storeManager);
    const statusBarManager = new statusBar_1.StatusBarManager();
    const saveInterceptor = new saveInterceptor_1.SaveInterceptor(diagnosticsManager, storeManager);
    const treeProvider = new treeProvider_1.CodeScoutTreeProvider(storeManager);
    // Watch for dynamically added workspace folders
    context.subscriptions.push(vscode.workspace.onDidChangeWorkspaceFolders((event) => {
        for (const folder of event.added) {
            const scoutDir = path.join(folder.uri.fsPath, '.codescout');
            if (!fs.existsSync(scoutDir)) {
                projectInitializer_1.ProjectInitializer.initializeProject(folder.uri.fsPath);
            }
        }
        storeManager.discoverContractsFile();
        treeProvider.refresh();
    }));
    // Command: Initialize .codescout folder manually
    context.subscriptions.push(vscode.commands.registerCommand('codescout.initProject', (targetUri) => {
        const targetPath = targetUri && targetUri.fsPath ? targetUri.fsPath : undefined;
        const success = projectInitializer_1.ProjectInitializer.initializeProject(targetPath);
        if (success) {
            storeManager.discoverContractsFile();
            treeProvider.refresh();
            vscode.window.showInformationMessage('🛡️ CodeScout: Initialized .codescout folder with contract.json, scripts, and workflows.');
        }
        else {
            vscode.window.showErrorMessage('CodeScout: Please open a workspace folder to initialize .codescout.');
        }
    }));
    // Command: Scan & Baseline Workspace Contracts
    context.subscriptions.push(vscode.commands.registerCommand('codescout.scanWorkspaceContracts', async () => {
        const count = await storeManager.autoDiscoverWorkspaceContracts();
        treeProvider.refresh();
        vscode.window.showInformationMessage(`🛡️ CodeScout: Discovered and baselined ${count} C# contracts in contract.json.`);
    }));
    // Register Save Interceptor and keybindings
    saveInterceptor.register(context);
    // Register TreeView in Activity Bar
    context.subscriptions.push(vscode.window.registerTreeDataProvider('codescoutContractsView', treeProvider));
    // Register Quick Fix Lightbulb Code Actions
    context.subscriptions.push(vscode.languages.registerCodeActionsProvider('csharp', new codeActions_1.CodeScoutCodeActionProvider(), {
        providedCodeActionKinds: codeActions_1.CodeScoutCodeActionProvider.providedCodeActionKinds
    }));
    // Debounce timer for real-time document typing
    let changeTimer = null;
    const isCSharpDoc = (doc) => {
        return doc.languageId === 'csharp' || doc.fileName.toLowerCase().endsWith('.cs');
    };
    // Listen to active document edits
    context.subscriptions.push(vscode.workspace.onDidChangeTextDocument((event) => {
        if (!isCSharpDoc(event.document))
            return;
        if (changeTimer)
            clearTimeout(changeTimer);
        changeTimer = setTimeout(async () => {
            const res = await diagnosticsManager.updateDiagnostics(event.document);
            statusBarManager.updateState(res);
        }, 100);
    }));
    // Listen to document opens
    context.subscriptions.push(vscode.workspace.onDidOpenTextDocument(async (doc) => {
        if (!isCSharpDoc(doc))
            return;
        const res = await diagnosticsManager.updateDiagnostics(doc);
        statusBarManager.updateState(res);
    }));
    // Listen to active editor switches
    context.subscriptions.push(vscode.window.onDidChangeActiveTextEditor(async (editor) => {
        if (editor && isCSharpDoc(editor.document)) {
            const res = await diagnosticsManager.updateDiagnostics(editor.document);
            statusBarManager.updateState(res);
        }
        else {
            statusBarManager.setInitialState();
        }
    }));
    // Initial validation if a C# file is already open
    if (vscode.window.activeTextEditor && isCSharpDoc(vscode.window.activeTextEditor.document)) {
        diagnosticsManager.updateDiagnostics(vscode.window.activeTextEditor.document).then((res) => {
            statusBarManager.updateState(res);
        });
    }
    // Command: Analyze Invariants manually
    context.subscriptions.push(vscode.commands.registerCommand('codescout.analyzeInvariants', async () => {
        const editor = vscode.window.activeTextEditor;
        if (!editor || !isCSharpDoc(editor.document)) {
            vscode.window.showInformationMessage('CodeScout: Please open a C# contract file to analyze.');
            return;
        }
        const res = await diagnosticsManager.updateDiagnostics(editor.document);
        statusBarManager.updateState(res);
        if (res && res.hasViolation) {
            const v = res.violations[0];
            vscode.window.showErrorMessage(`[CodeScout ${v.ruleId}] ${v.title}: ${v.summary}\nDownstream Consumers at Risk: ${res.impactedServices.join(', ')}`);
        }
        else {
            vscode.window.showInformationMessage('🛡️ CodeScout: All architectural contract invariants satisfied. In-sync!');
        }
    }));
    // Command: Show Blast Radius
    context.subscriptions.push(vscode.commands.registerCommand('codescout.showBlastRadius', async () => {
        const editor = vscode.window.activeTextEditor;
        if (!editor) {
            vscode.commands.executeCommand('codescoutContractsView.focus');
            return;
        }
        const latest = diagnosticsManager.getLatestResult(editor.document.uri);
        if (latest && latest.hasViolation) {
            const v = latest.violations[0];
            vscode.window.showWarningMessage(`💥 CodeScout Blast Radius:\nRule: ${v.ruleId} (${v.title})\nAffected Downstream: ${v.impactedConsumers.join(', ')}\nRemedy: ${v.remedy}`, 'Revert Baseline', 'Force Accept (Ctrl+Alt+S)').then((choice) => {
                if (choice === 'Revert Baseline') {
                    vscode.commands.executeCommand('codescout.revertBaseline');
                }
                else if (choice === 'Force Accept (Ctrl+Alt+S)') {
                    vscode.commands.executeCommand('codescout.forceAcceptBaseline');
                }
            });
        }
        else {
            vscode.commands.executeCommand('codescoutContractsView.focus');
            vscode.window.showInformationMessage('🛡️ CodeScout: Active contract has 0 violations. All downstream services safe.');
        }
    }));
    // Command: Open contract.json baseline
    context.subscriptions.push(vscode.commands.registerCommand('codescout.openContractsJson', async () => {
        const filePath = storeManager.discoverContractsFile();
        if (filePath) {
            const doc = await vscode.workspace.openTextDocument(filePath);
            await vscode.window.showTextDocument(doc);
        }
        else {
            vscode.window.showWarningMessage('CodeScout: No .codescout/contract.json baseline found in workspace.');
        }
    }));
    // Disposables cleanup
    context.subscriptions.push(diagnosticsManager);
    context.subscriptions.push(statusBarManager);
}
function deactivate() {
    console.log('[CodeScout] Extension deactivated.');
}
//# sourceMappingURL=extension.js.map