import * as vscode from 'vscode';
import * as fs from 'fs';
import { DiagnosticsManager } from './diagnostics';
import { ContractStoreManager } from './contractStore';
import { EndpointContract, PropertyDef } from './types';

export class SaveInterceptor {
    constructor(
        private diagnostics: DiagnosticsManager,
        private storeManager: ContractStoreManager
    ) {}

    public register(context: vscode.ExtensionContext) {
        // 1. Hook into document will-save event
        context.subscriptions.push(
            vscode.workspace.onWillSaveTextDocument(async (event) => {
                if (event.document.languageId !== 'csharp') return;

                const config = vscode.workspace.getConfiguration('codescout');
                if (!config.get<boolean>('interceptOnSave', true)) return;

                // Ensure latest diagnostics are calculated
                const latest = await this.diagnostics.updateDiagnostics(event.document);

                if (latest && latest.hasViolation) {
                    // Show modal intercept dialog to the developer
                    const v = latest.violations[0];
                    const consumers = latest.impactedServices.join(', ');

                    const choice = await vscode.window.showWarningMessage(
                        `💥 [CodeScout] Invariant Breach Intercepted!\nRule: ${v.ruleId} - ${v.title}\n${v.summary}\nBlast Radius: ${consumers}`,
                        { modal: true },
                        'Force Accept & Update Baseline (Ctrl+Alt+S)',
                        'Revert to Safe Baseline',
                        'Cancel'
                    );

                    if (choice === 'Force Accept & Update Baseline (Ctrl+Alt+S)') {
                        await this.forceAcceptBaseline(event.document);
                    } else if (choice === 'Revert to Safe Baseline') {
                        await this.revertToBaseline(event.document);
                    }
                } else {
                    // Clean save: automatically synchronize contract.json baseline
                    await this.syncCleanBaseline(event.document);
                }
            })
        );

        // 2. Command: Force Accept & Update Baseline (Ctrl+Alt+S)
        context.subscriptions.push(
            vscode.commands.registerCommand('codescout.forceAcceptBaseline', async () => {
                const editor = vscode.window.activeTextEditor;
                if (!editor || editor.document.languageId !== 'csharp') {
                    vscode.window.showInformationMessage('CodeScout: Open an active C# contract file to promote baseline.');
                    return;
                }
                await this.forceAcceptBaseline(editor.document);
            })
        );

        // 3. Command: Revert to Safe Baseline (Ctrl+Alt+R)
        context.subscriptions.push(
            vscode.commands.registerCommand('codescout.revertBaseline', async () => {
                const editor = vscode.window.activeTextEditor;
                if (!editor || editor.document.languageId !== 'csharp') return;
                await this.revertToBaseline(editor.document);
            })
        );
    }

    public async syncCleanBaseline(document: vscode.TextDocument) {
        const text = document.getText();
        const classMatch = text.match(/\b(?:class|record)\s+([A-Za-z0-9_]+)\b/);
        if (!classMatch) return;

        const className = classMatch[1];
        if (['Program', 'Startup', 'AssemblyInfo', 'ApplicationDbContext', 'ErrorViewModel'].includes(className)) return;

        const store = this.storeManager.getStore();
        if (!store) return;

        const route = `/api/${className.toLowerCase()}`;
        const existing = store.endpoints[route];

        const newProperties = this.extractProperties(text);
        if (Object.keys(newProperties).length === 0) return;

        const updatedContract: Partial<EndpointContract> = {
            route: route,
            dtoName: className,
            serviceName: `${className}Service`,
            controllerName: className,
            actionName: 'Post',
            httpMethod: 'POST',
            rawCode: text,
            properties: newProperties,
            impactedConsumers: existing?.impactedConsumers || [`${className}ConsumerClient`],
            status: 'IN_SYNC'
        };

        this.storeManager.promoteContract(route, updatedContract, false);
    }

    public async forceAcceptBaseline(document: vscode.TextDocument) {
        const text = document.getText();
        const classMatch = text.match(/\b(?:class|record)\s+([A-Za-z0-9_]+)\b/);
        if (!classMatch) {
            vscode.window.showErrorMessage('CodeScout: Could not locate DTO/Model class name in document.');
            return;
        }

        const className = classMatch[1];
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

        const newProperties = this.extractProperties(text);

        const updatedContract: Partial<EndpointContract> = {
            route: targetRoute,
            dtoName: className,
            serviceName: `${className}Service`,
            controllerName: className,
            actionName: 'Post',
            httpMethod: 'POST',
            rawCode: text,
            properties: newProperties,
            impactedConsumers: store.endpoints[targetRoute]?.impactedConsumers || [`${className}ConsumerClient`]
        };

        const success = this.storeManager.promoteContract(targetRoute, updatedContract, !isNew);

        if (success) {
            if (isNew) {
                vscode.window.showInformationMessage(
                    `🛡️ CodeScout: New contract baseline recorded for '${className}' (${targetRoute}) in .codescout/contract.json.`
                );
            } else {
                vscode.window.showInformationMessage(
                    `🚀 CodeScout: Contract promoted to new baseline version! .codescout/contract.json updated.`
                );
            }
            // Re-run diagnostics to clear warnings
            await this.diagnostics.updateDiagnostics(document);
        } else {
            vscode.window.showErrorMessage('CodeScout: Failed to update .codescout/contract.json.');
        }
    }

    public async revertToBaseline(document: vscode.TextDocument) {
        const text = document.getText();
        const classMatch = text.match(/\b(?:class|record)\s+([A-Za-z0-9_]+)\b/);
        if (!classMatch) return;

        const className = classMatch[1];
        const contract = this.storeManager.getContractForDto(className);

        let safeCode: string | null = null;
        let versionLabel = 'baseline';

        if (contract && contract.rawCode) {
            safeCode = contract.rawCode;
            versionLabel = contract.version;
        } else if (fs.existsSync(document.uri.fsPath)) {
            try {
                safeCode = fs.readFileSync(document.uri.fsPath, 'utf-8');
                versionLabel = 'on-disk version';
            } catch {
                // Ignore read error
            }
        }

        if (!safeCode) {
            vscode.window.showWarningMessage(`CodeScout: No saved baseline snapshot found for '${className}'.`);
            return;
        }

        const edit = new vscode.WorkspaceEdit();
        const fullRange = new vscode.Range(
            document.positionAt(0),
            document.positionAt(document.getText().length)
        );

        edit.replace(document.uri, fullRange, safeCode);
        await vscode.workspace.applyEdit(edit);
        await this.diagnostics.updateDiagnostics(document);

        vscode.window.showInformationMessage(`🛡️ CodeScout: Reverted '${className}' to approved baseline (${versionLabel}).`);
    }

    private extractProperties(text: string): { [name: string]: PropertyDef } {
        const properties: { [name: string]: PropertyDef } = {};
        const lines = text.split(/\r?\n/);

        for (let i = 0; i < lines.length; i++) {
            const line = lines[i];
            const propMatch = line.match(/^\s*public\s+(?:(?:virtual|override|required|new|readonly)\s+)*([A-Za-z0-9_<>?\[\], ]+?)\s+([A-Za-z0-9_]+)\s*(?:\{|=>)/);
            if (propMatch) {
                const pType = propMatch[1].trim();
                const pName = propMatch[2].trim();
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
}
