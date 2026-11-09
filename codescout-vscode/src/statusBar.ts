import * as vscode from 'vscode';
import { ValidationResult } from './types';

export class StatusBarManager {
    private item: vscode.StatusBarItem;

    constructor() {
        this.item = vscode.window.createStatusBarItem(vscode.StatusBarAlignment.Left, 100);
        this.item.command = 'codescout.showBlastRadius';
        this.setInitialState();
        this.item.show();
    }

    public setInitialState() {
        this.item.text = '$(shield) CodeScout: Active';
        this.item.tooltip = 'CodeScout Architectural Invariant Radar is watching the workspace buffer.';
        this.item.backgroundColor = undefined;
    }

    public updateState(result: ValidationResult | null) {
        if (!result) {
            this.setInitialState();
            return;
        }

        if (result.hasViolation) {
            this.item.text = `$(alert) CodeScout: ${result.violations.length} Invariant Breached (${result.impactedServices.length} at risk)`;
            this.item.tooltip = `CRITICAL: ${result.violations[0].summary}\nBlast Radius: ${result.impactedServices.join(', ')}\nClick to inspect blast radius.`;
            this.item.backgroundColor = new vscode.ThemeColor('statusBarItem.errorBackground');
        } else if (result.activeRoute) {
            this.item.text = '$(shield-check) CodeScout: 100% In-Sync';
            this.item.tooltip = `Active contract '${result.activeRoute}' matches baseline. All consumers in harmony.`;
            this.item.backgroundColor = undefined;
        } else {
            this.item.text = '$(shield) CodeScout: Ready';
            this.item.tooltip = 'Active file is untracked. Press Ctrl+Alt+S to snapshot as a contract baseline.';
            this.item.backgroundColor = undefined;
        }
    }

    public dispose() {
        this.item.dispose();
    }
}
