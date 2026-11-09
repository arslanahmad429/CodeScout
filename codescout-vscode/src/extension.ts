import * as vscode from 'vscode';
import { ContractStoreManager } from './contractStore';
import { DiagnosticsManager } from './diagnostics';
import { StatusBarManager } from './statusBar';
import { SaveInterceptor } from './saveInterceptor';
import { CodeScoutTreeProvider } from './treeProvider';
import { CodeScoutCodeActionProvider } from './codeActions';

export function activate(context: vscode.ExtensionContext) {
    console.log('[CodeScout] Sentinel Extension activated.');

    const storeManager = new ContractStoreManager();
    const diagnosticsManager = new DiagnosticsManager(storeManager);
    const statusBarManager = new StatusBarManager();
    const saveInterceptor = new SaveInterceptor(diagnosticsManager, storeManager);
    const treeProvider = new CodeScoutTreeProvider(storeManager);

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

    // Listen to active document edits
    context.subscriptions.push(
        vscode.workspace.onDidChangeTextDocument((event) => {
            if (event.document.languageId !== 'csharp') return;

            if (changeTimer) clearTimeout(changeTimer);
            changeTimer = setTimeout(async () => {
                const res = await diagnosticsManager.updateDiagnostics(event.document);
                statusBarManager.updateState(res);
            }, 250);
        })
    );

    // Listen to active editor switches
    context.subscriptions.push(
        vscode.window.onDidChangeActiveTextEditor(async (editor) => {
            if (editor && editor.document.languageId === 'csharp') {
                const res = await diagnosticsManager.updateDiagnostics(editor.document);
                statusBarManager.updateState(res);
            } else {
                statusBarManager.setInitialState();
            }
        })
    );

    // Initial validation if a C# file is already open
    if (vscode.window.activeTextEditor && vscode.window.activeTextEditor.document.languageId === 'csharp') {
        diagnosticsManager.updateDiagnostics(vscode.window.activeTextEditor.document).then((res) => {
            statusBarManager.updateState(res);
        });
    }

    // Command: Analyze Invariants manually
    context.subscriptions.push(
        vscode.commands.registerCommand('codescout.analyzeInvariants', async () => {
            const editor = vscode.window.activeTextEditor;
            if (!editor || editor.document.languageId !== 'csharp') {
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

    // Command: Open contracts.json baseline
    context.subscriptions.push(
        vscode.commands.registerCommand('codescout.openContractsJson', async () => {
            const filePath = storeManager.discoverContractsFile();
            if (filePath) {
                const doc = await vscode.workspace.openTextDocument(filePath);
                await vscode.window.showTextDocument(doc);
            } else {
                vscode.window.showWarningMessage('CodeScout: No .codescout/contracts.json baseline found in workspace.');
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
