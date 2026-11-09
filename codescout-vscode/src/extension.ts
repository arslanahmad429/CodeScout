import * as vscode from 'vscode';
import * as path from 'path';
import * as fs from 'fs';
import { ContractStoreManager } from './contractStore';
import { DiagnosticsManager } from './diagnostics';
import { StatusBarManager } from './statusBar';
import { SaveInterceptor } from './saveInterceptor';
import { CodeScoutTreeProvider } from './treeProvider';
import { CodeScoutCodeActionProvider } from './codeActions';
import { ProjectInitializer } from './projectInitializer';

export function activate(context: vscode.ExtensionContext) {
    console.log('[CodeScout] Sentinel Extension activated.');

    // 1. Auto-check and initialize .codescout in all active workspace folders if missing
    if (vscode.workspace.workspaceFolders && vscode.workspace.workspaceFolders.length > 0) {
        for (const folder of vscode.workspace.workspaceFolders) {
            const scoutDir = path.join(folder.uri.fsPath, '.codescout');
            if (!fs.existsSync(scoutDir)) {
                ProjectInitializer.initializeProject(folder.uri.fsPath);
            }
        }
    }

    const storeManager = new ContractStoreManager();
    const diagnosticsManager = new DiagnosticsManager(storeManager);
    const statusBarManager = new StatusBarManager();
    const saveInterceptor = new SaveInterceptor(diagnosticsManager, storeManager);
    const treeProvider = new CodeScoutTreeProvider(storeManager);

    // Watch for dynamically added workspace folders
    context.subscriptions.push(
        vscode.workspace.onDidChangeWorkspaceFolders((event) => {
            for (const folder of event.added) {
                const scoutDir = path.join(folder.uri.fsPath, '.codescout');
                if (!fs.existsSync(scoutDir)) {
                    ProjectInitializer.initializeProject(folder.uri.fsPath);
                }
            }
            storeManager.discoverContractsFile();
            treeProvider.refresh();
        })
    );

    // Command: Initialize .codescout folder manually
    context.subscriptions.push(
        vscode.commands.registerCommand('codescout.initProject', (targetUri?: vscode.Uri) => {
            const targetPath = targetUri && targetUri.fsPath ? targetUri.fsPath : undefined;
            const success = ProjectInitializer.initializeProject(targetPath);
            if (success) {
                storeManager.discoverContractsFile();
                treeProvider.refresh();
                vscode.window.showInformationMessage('🛡️ CodeScout: Initialized .codescout folder with contract.json, scripts, and workflows.');
            } else {
                vscode.window.showErrorMessage('CodeScout: Please open a workspace folder to initialize .codescout.');
            }
        })
    );

    // Command: Scan & Baseline Workspace Contracts
    context.subscriptions.push(
        vscode.commands.registerCommand('codescout.scanWorkspaceContracts', async () => {
            const count = await storeManager.autoDiscoverWorkspaceContracts();
            treeProvider.refresh();
            vscode.window.showInformationMessage(`🛡️ CodeScout: Discovered and baselined ${count} C# contracts in contract.json.`);
        })
    );

    // Register Save Interceptor and keybindings
    saveInterceptor.register(context);

    // Register TreeView in Activity Bar
    context.subscriptions.push(
        vscode.window.registerTreeDataProvider('codescoutContractsView', treeProvider)
    );

    // Register Quick Fix Lightbulb Code Actions
    context.subscriptions.push(
        vscode.languages.registerCodeActionsProvider('csharp', new CodeScoutCodeActionProvider(), {
            providedCodeActionKinds: CodeScoutCodeActionProvider.providedCodeActionKinds
        })
    );

    // Debounce timer for real-time document typing
    let changeTimer: NodeJS.Timeout | null = null;

    const isCSharpDoc = (doc: vscode.TextDocument) => {
        return doc.languageId === 'csharp' || doc.fileName.toLowerCase().endsWith('.cs');
    };

    // Listen to active document edits
    context.subscriptions.push(
        vscode.workspace.onDidChangeTextDocument((event) => {
            if (!isCSharpDoc(event.document)) return;

            if (changeTimer) clearTimeout(changeTimer);
            changeTimer = setTimeout(async () => {
                const res = await diagnosticsManager.updateDiagnostics(event.document);
                statusBarManager.updateState(res);
            }, 100);
        })
    );

    // Listen to document opens
    context.subscriptions.push(
        vscode.workspace.onDidOpenTextDocument(async (doc) => {
            if (!isCSharpDoc(doc)) return;
            const res = await diagnosticsManager.updateDiagnostics(doc);
            statusBarManager.updateState(res);
        })
    );

    // Listen to active editor switches
    context.subscriptions.push(
        vscode.window.onDidChangeActiveTextEditor(async (editor) => {
            if (editor && isCSharpDoc(editor.document)) {
                const res = await diagnosticsManager.updateDiagnostics(editor.document);
                statusBarManager.updateState(res);
            } else {
                statusBarManager.setInitialState();
            }
        })
    );

    // Initial validation if a C# file is already open
    if (vscode.window.activeTextEditor && isCSharpDoc(vscode.window.activeTextEditor.document)) {
        diagnosticsManager.updateDiagnostics(vscode.window.activeTextEditor.document).then((res) => {
            statusBarManager.updateState(res);
        });
    }

    // Command: Analyze Invariants manually
    context.subscriptions.push(
        vscode.commands.registerCommand('codescout.analyzeInvariants', async () => {
            const editor = vscode.window.activeTextEditor;
            if (!editor || !isCSharpDoc(editor.document)) {
                vscode.window.showInformationMessage('CodeScout: Please open a C# contract file to analyze.');
                return;
            }

            const res = await diagnosticsManager.updateDiagnostics(editor.document);
            statusBarManager.updateState(res);

            if (res && res.hasViolation) {
                const v = res.violations[0];
                vscode.window.showErrorMessage(
                    `[CodeScout ${v.ruleId}] ${v.title}: ${v.summary}\nDownstream Consumers at Risk: ${res.impactedServices.join(', ')}`
                );
            } else {
                vscode.window.showInformationMessage('🛡️ CodeScout: All architectural contract invariants satisfied. In-sync!');
            }
        })
    );

    // Command: Show Blast Radius
    context.subscriptions.push(
        vscode.commands.registerCommand('codescout.showBlastRadius', async () => {
            const editor = vscode.window.activeTextEditor;
            if (!editor) {
                vscode.commands.executeCommand('codescoutContractsView.focus');
                return;
            }

            const latest = diagnosticsManager.getLatestResult(editor.document.uri);
            if (latest && latest.hasViolation) {
                const v = latest.violations[0];
                vscode.window.showWarningMessage(
                    `💥 CodeScout Blast Radius:\nRule: ${v.ruleId} (${v.title})\nAffected Downstream: ${v.impactedConsumers.join(', ')}\nRemedy: ${v.remedy}`,
                    'Revert Baseline',
                    'Force Accept (Ctrl+Alt+S)'
                ).then((choice) => {
                    if (choice === 'Revert Baseline') {
                        vscode.commands.executeCommand('codescout.revertBaseline');
                    } else if (choice === 'Force Accept (Ctrl+Alt+S)') {
                        vscode.commands.executeCommand('codescout.forceAcceptBaseline');
                    }
                });
            } else {
                vscode.commands.executeCommand('codescoutContractsView.focus');
                vscode.window.showInformationMessage('🛡️ CodeScout: Active contract has 0 violations. All downstream services safe.');
            }
        })
    );

    // Command: Open contract.json baseline
    context.subscriptions.push(
        vscode.commands.registerCommand('codescout.openContractsJson', async () => {
            const filePath = storeManager.discoverContractsFile();
            if (filePath) {
                const doc = await vscode.workspace.openTextDocument(filePath);
                await vscode.window.showTextDocument(doc);
            } else {
                vscode.window.showWarningMessage('CodeScout: No .codescout/contract.json baseline found in workspace.');
            }
        })
    );

    // Disposables cleanup
    context.subscriptions.push(diagnosticsManager);
    context.subscriptions.push(statusBarManager);
}

export function deactivate() {
    console.log('[CodeScout] Extension deactivated.');
}
