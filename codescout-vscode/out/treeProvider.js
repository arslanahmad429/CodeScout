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
exports.ScoutTreeItem = exports.CodeScoutTreeProvider = void 0;
const vscode = __importStar(require("vscode"));
class CodeScoutTreeProvider {
    constructor(storeManager) {
        this.storeManager = storeManager;
        this._onDidChangeTreeData = new vscode.EventEmitter();
        this.onDidChangeTreeData = this._onDidChangeTreeData.event;
        storeManager.onBaselineChanged(() => {
            this._onDidChangeTreeData.fire();
        });
    }
    refresh() {
        this._onDidChangeTreeData.fire();
    }
    getTreeItem(element) {
        return element;
    }
    getChildren(element) {
        const store = this.storeManager.getStore();
        if (!store || !store.endpoints) {
            return Promise.resolve([
                new ScoutTreeItem('No .codescout/contracts.json baseline found', vscode.TreeItemCollapsibleState.None, 'info')
            ]);
        }
        if (!element) {
            // Root items: Endpoints
            const items = [];
            for (const route in store.endpoints) {
                const ep = store.endpoints[route];
                const label = `${ep.httpMethod || 'API'} ${route} (${ep.version || 'v1.0'})`;
                const item = new ScoutTreeItem(label, vscode.TreeItemCollapsibleState.Expanded, 'endpoint', ep);
                item.iconPath = new vscode.ThemeIcon('symbol-interface');
                items.push(item);
            }
            return Promise.resolve(items);
        }
        if (element.contextValue === 'endpoint' && element.contract) {
            const ep = element.contract;
            const children = [];
            // Child 1: DTO Model
            const dtoItem = new ScoutTreeItem(`DTO: ${ep.dtoName} (${Object.keys(ep.properties || {}).length} properties)`, vscode.TreeItemCollapsibleState.Collapsed, 'dto', ep);
            dtoItem.iconPath = new vscode.ThemeIcon('symbol-class');
            children.push(dtoItem);
            // Child 2: Consumers (Blast Radius)
            const consumerCount = (ep.impactedConsumers || []).length;
            const blastItem = new ScoutTreeItem(`Consumers (${consumerCount} registered)`, vscode.TreeItemCollapsibleState.Expanded, 'consumers-group', ep);
            blastItem.iconPath = new vscode.ThemeIcon('radio-tower');
            children.push(blastItem);
            return Promise.resolve(children);
        }
        if (element.contextValue === 'dto' && element.contract) {
            const props = element.contract.properties || {};
            const propItems = [];
            for (const pName in props) {
                const p = props[pName];
                const pItem = new ScoutTreeItem(`${p.type} ${p.name}`, vscode.TreeItemCollapsibleState.None, 'property');
                pItem.iconPath = new vscode.ThemeIcon('symbol-property');
                propItems.push(pItem);
            }
            return Promise.resolve(propItems);
        }
        if (element.contextValue === 'consumers-group' && element.contract) {
            const consumers = element.contract.impactedConsumers || [];
            const items = consumers.map((c) => {
                const item = new ScoutTreeItem(c, vscode.TreeItemCollapsibleState.None, 'consumer');
                item.iconPath = new vscode.ThemeIcon('server-process');
                item.tooltip = `Consumer Service: ${c}\nFailure on contract breach: Deserialization / Crash.`;
                return item;
            });
            return Promise.resolve(items);
        }
        return Promise.resolve([]);
    }
}
exports.CodeScoutTreeProvider = CodeScoutTreeProvider;
class ScoutTreeItem extends vscode.TreeItem {
    constructor(label, collapsibleState, contextValue, contract) {
        super(label, collapsibleState);
        this.label = label;
        this.collapsibleState = collapsibleState;
        this.contextValue = contextValue;
        this.contract = contract;
    }
}
exports.ScoutTreeItem = ScoutTreeItem;
//# sourceMappingURL=treeProvider.js.map