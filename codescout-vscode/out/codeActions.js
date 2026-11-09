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
exports.CodeScoutCodeActionProvider = void 0;
const vscode = __importStar(require("vscode"));
class CodeScoutCodeActionProvider {
    provideCodeActions(document, range, context) {
        const actions = [];
        // Check if cursor is on a CodeScout diagnostic
        const codescoutDiags = context.diagnostics.filter((d) => d.source === 'CodeScout Sentinel');
        if (codescoutDiags.length > 0) {
            // Action 1: Force Accept Baseline
            const forceAction = new vscode.CodeAction('CodeScout: Forcefully accept this change & update baseline (Ctrl+Alt+S)', vscode.CodeActionKind.QuickFix);
            forceAction.command = {
                command: 'codescout.forceAcceptBaseline',
                title: 'Force Accept Baseline'
            };
            forceAction.isPreferred = false;
            actions.push(forceAction);
            // Action 2: Revert to Safe Baseline
            const revertAction = new vscode.CodeAction('CodeScout: Revert to approved baseline (Ctrl+Alt+R)', vscode.CodeActionKind.QuickFix);
            revertAction.command = {
                command: 'codescout.revertBaseline',
                title: 'Revert to Baseline'
            };
            revertAction.isPreferred = true;
            actions.push(revertAction);
            // Action 3: Inspect Blast Radius
            const blastAction = new vscode.CodeAction('CodeScout: Inspect downstream consumer blast radius', vscode.CodeActionKind.QuickFix);
            blastAction.command = {
                command: 'codescout.showBlastRadius',
                title: 'Show Blast Radius'
            };
            actions.push(blastAction);
        }
        return actions;
    }
}
exports.CodeScoutCodeActionProvider = CodeScoutCodeActionProvider;
CodeScoutCodeActionProvider.providedCodeActionKinds = [vscode.CodeActionKind.QuickFix];
//# sourceMappingURL=codeActions.js.map