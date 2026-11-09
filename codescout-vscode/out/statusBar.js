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
exports.StatusBarManager = void 0;
const vscode = __importStar(require("vscode"));
class StatusBarManager {
    constructor() {
        this.item = vscode.window.createStatusBarItem(vscode.StatusBarAlignment.Left, 100);
        this.item.command = 'codescout.showBlastRadius';
        this.setInitialState();
        this.item.show();
    }
    setInitialState() {
        this.item.text = '$(shield) CodeScout: Active';
        this.item.tooltip = 'CodeScout Architectural Invariant Radar is watching the workspace buffer.';
        this.item.backgroundColor = undefined;
    }
    updateState(result) {
        if (!result) {
            this.setInitialState();
            return;
        }
        if (result.hasViolation) {
            this.item.text = `$(alert) CodeScout: ${result.violations.length} Invariant Breached (${result.impactedServices.length} at risk)`;
            this.item.tooltip = `CRITICAL: ${result.violations[0].summary}\nBlast Radius: ${result.impactedServices.join(', ')}\nClick to inspect blast radius.`;
            this.item.backgroundColor = new vscode.ThemeColor('statusBarItem.errorBackground');
        }
        else if (result.activeRoute) {
            this.item.text = '$(shield-check) CodeScout: 100% In-Sync';
            this.item.tooltip = `Active contract '${result.activeRoute}' matches baseline. All consumers in harmony.`;
            this.item.backgroundColor = undefined;
        }
        else {
            this.item.text = '$(shield) CodeScout: Ready';
            this.item.tooltip = 'Active file is untracked. Press Ctrl+Alt+S to snapshot as a contract baseline.';
            this.item.backgroundColor = undefined;
        }
    }
    dispose() {
        this.item.dispose();
    }
}
exports.StatusBarManager = StatusBarManager;
//# sourceMappingURL=statusBar.js.map