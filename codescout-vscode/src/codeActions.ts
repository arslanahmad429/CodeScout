import * as vscode from 'vscode';

export class CodeScoutCodeActionProvider implements vscode.CodeActionProvider {
    public static readonly providedCodeActionKinds = [vscode.CodeActionKind.QuickFix];

    provideCodeActions(
        document: vscode.TextDocument,
        range: vscode.Range | vscode.Selection,
        context: vscode.CodeActionContext
    ): vscode.CodeAction[] {
        const actions: vscode.CodeAction[] = [];

        // Check if cursor is on a CodeScout diagnostic
        const codescoutDiags = context.diagnostics.filter((d) => d.source === 'CodeScout Sentinel');

        if (codescoutDiags.length > 0) {
            // Action 1: Force Accept Baseline
            const forceAction = new vscode.CodeAction(
                'CodeScout: Forcefully accept this change & update baseline (Ctrl+Alt+S)',
                vscode.CodeActionKind.QuickFix
            );
            forceAction.command = {
                command: 'codescout.forceAcceptBaseline',
                title: 'Force Accept Baseline'
            };
            forceAction.isPreferred = false;
            actions.push(forceAction);

            // Action 2: Revert to Safe Baseline
            const revertAction = new vscode.CodeAction(
                'CodeScout: Revert to approved baseline (Ctrl+Alt+R)',
                vscode.CodeActionKind.QuickFix
            );
            revertAction.command = {
                command: 'codescout.revertBaseline',
                title: 'Revert to Baseline'
            };
            revertAction.isPreferred = true;
            actions.push(revertAction);

            // Action 3: Inspect Blast Radius
            const blastAction = new vscode.CodeAction(
                'CodeScout: Inspect downstream consumer blast radius',
                vscode.CodeActionKind.QuickFix
            );
            blastAction.command = {
                command: 'codescout.showBlastRadius',
                title: 'Show Blast Radius'
            };
            actions.push(blastAction);
        }

        return actions;
    }
}
