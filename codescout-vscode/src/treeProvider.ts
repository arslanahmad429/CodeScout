import * as vscode from 'vscode';
import { ContractStoreManager } from './contractStore';
import { ContractStore, EndpointContract } from './types';

export class CodeScoutTreeProvider implements vscode.TreeDataProvider<ScoutTreeItem> {
    private _onDidChangeTreeData = new vscode.EventEmitter<ScoutTreeItem | undefined | null | void>();
    readonly onDidChangeTreeData = this._onDidChangeTreeData.event;

    constructor(private storeManager: ContractStoreManager) {
        storeManager.onBaselineChanged(() => {
            this._onDidChangeTreeData.fire();
        });
    }

    refresh(): void {
        this._onDidChangeTreeData.fire();
    }

    getTreeItem(element: ScoutTreeItem): vscode.TreeItem {
        return element;
    }

    getChildren(element?: ScoutTreeItem): Thenable<ScoutTreeItem[]> {
        const store = this.storeManager.getStore();
        if (!store || !store.endpoints) {
            return Promise.resolve([
                new ScoutTreeItem('No .codescout/contracts.json baseline found', vscode.TreeItemCollapsibleState.None, 'info')
            ]);
        }

        if (!element) {
            // Root items: Endpoints
            const items: ScoutTreeItem[] = [];
            for (const route in store.endpoints) {
                const ep = store.endpoints[route];
                const label = `${ep.httpMethod || 'API'} ${route} (${ep.version || 'v1.0'})`;
                const item = new ScoutTreeItem(
                    label,
                    vscode.TreeItemCollapsibleState.Expanded,
                    'endpoint',
                    ep
                );
                item.iconPath = new vscode.ThemeIcon('symbol-interface');
                items.push(item);
            }
            return Promise.resolve(items);
        }

        if (element.contextValue === 'endpoint' && element.contract) {
            const ep = element.contract;
            const children: ScoutTreeItem[] = [];

            // Child 1: DTO Model
            const dtoItem = new ScoutTreeItem(
                `DTO: ${ep.dtoName} (${Object.keys(ep.properties || {}).length} properties)`,
                vscode.TreeItemCollapsibleState.Collapsed,
                'dto',
                ep
            );
            dtoItem.iconPath = new vscode.ThemeIcon('symbol-class');
            children.push(dtoItem);

            // Child 2: Consumers (Blast Radius)
            const consumerCount = (ep.impactedConsumers || []).length;
            const blastItem = new ScoutTreeItem(
                `Consumers (${consumerCount} registered)`,
                vscode.TreeItemCollapsibleState.Expanded,
                'consumers-group',
                ep
            );
            blastItem.iconPath = new vscode.ThemeIcon('radio-tower');
            children.push(blastItem);

            return Promise.resolve(children);
        }

        if (element.contextValue === 'dto' && element.contract) {
            const props = element.contract.properties || {};
            const propItems: ScoutTreeItem[] = [];
            for (const pName in props) {
                const p = props[pName];
                const pItem = new ScoutTreeItem(
                    `${p.type} ${p.name}`,
                    vscode.TreeItemCollapsibleState.None,
                    'property'
                );
                pItem.iconPath = new vscode.ThemeIcon('symbol-property');
                propItems.push(pItem);
            }
            return Promise.resolve(propItems);
        }

        if (element.contextValue === 'consumers-group' && element.contract) {
            const consumers = element.contract.impactedConsumers || [];
            const items: ScoutTreeItem[] = consumers.map((c) => {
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

export class ScoutTreeItem extends vscode.TreeItem {
    constructor(
        public readonly label: string,
        public readonly collapsibleState: vscode.TreeItemCollapsibleState,
        public readonly contextValue: string,
        public readonly contract?: EndpointContract
    ) {
        super(label, collapsibleState);
    }
}
