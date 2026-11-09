import * as vscode from 'vscode';
import * as fs from 'fs';
import * as path from 'path';
import { ContractStore, EndpointContract } from './types';

export class ContractStoreManager {
    private store: ContractStore | null = null;
    private contractsFilePath: string | null = null;
    private onBaselineChangedEmitter = new vscode.EventEmitter<ContractStore>();
    public readonly onBaselineChanged = this.onBaselineChangedEmitter.event;

    constructor() {
        this.discoverContractsFile();
        this.setupWatcher();
    }

    public discoverContractsFile(fromDocumentUri?: vscode.Uri): string | null {
        // Strategy 1: Walk upwards from the active text document (if provided)
        if (fromDocumentUri && fromDocumentUri.scheme === 'file') {
            let currentDir = path.dirname(fromDocumentUri.fsPath);
            for (let i = 0; i < 6; i++) {
                const candidate = path.join(currentDir, '.codescout', 'contracts.json');
                if (fs.existsSync(candidate)) {
                    this.contractsFilePath = candidate;
                    this.loadBaseline();
                    return candidate;
                }
                const parent = path.dirname(currentDir);
                if (parent === currentDir) break;
                currentDir = parent;
            }
        }

        // Strategy 2: Check workspace folders and common subdirectories
        if (vscode.workspace.workspaceFolders && vscode.workspace.workspaceFolders.length > 0) {
            for (const folder of vscode.workspace.workspaceFolders) {
                const root = folder.uri.fsPath;
                const candidates = [
                    path.join(root, '.codescout', 'contracts.json'),
                    path.join(root, 'CodeScout', '.codescout', 'contracts.json'),
                    path.join(root, 'codescout', '.codescout', 'contracts.json'),
                ];
                for (const candidate of candidates) {
                    if (fs.existsSync(candidate)) {
                        this.contractsFilePath = candidate;
                        this.loadBaseline();
                        return candidate;
                    }
                }
            }
        }

        // Strategy 3: Fast async findFiles search
        vscode.workspace.findFiles('**/.codescout/contracts.json', '**/node_modules/**', 1).then((files) => {
            if (files && files.length > 0) {
                this.contractsFilePath = files[0].fsPath;
                this.loadBaseline();
            }
        });

        if (this.contractsFilePath && fs.existsSync(this.contractsFilePath)) {
            return this.contractsFilePath;
        }

        return null;
    }

    public loadBaseline(): ContractStore | null {
        if (!this.contractsFilePath || !fs.existsSync(this.contractsFilePath)) {
            return null;
        }

        try {
            const raw = fs.readFileSync(this.contractsFilePath, 'utf-8');
            this.store = JSON.parse(raw) as ContractStore;
            this.onBaselineChangedEmitter.fire(this.store);
            return this.store;
        } catch (err) {
            console.error('[CodeScout] Failed to parse contracts.json:', err);
            return null;
        }
    }

    public getStore(): ContractStore | null {
        if (!this.store) {
            this.discoverContractsFile();
            this.loadBaseline();
        }
        return this.store;
    }

    public getContractsFilePath(): string | null {
        return this.contractsFilePath;
    }

    public getContractForDto(dtoName: string): EndpointContract | null {
        const currentStore = this.getStore();
        if (!currentStore || !currentStore.endpoints) return null;

        for (const route in currentStore.endpoints) {
            const ep = currentStore.endpoints[route];
            if (ep.dtoName && ep.dtoName.toLowerCase() === dtoName.toLowerCase()) {
                return ep;
            }
        }
        return null;
    }

    public promoteContract(route: string, newContract: Partial<EndpointContract>, bumpVersion = true): boolean {
        const currentStore = this.getStore();
        if (!currentStore || !this.contractsFilePath) return false;

        const existing = currentStore.endpoints[route];
        let newVersion = existing ? existing.version : 'v1.0';

        if (bumpVersion && existing) {
            const match = existing.version.match(/v?(\d+\.?\d*)/);
            if (match) {
                const num = parseFloat(match[1]);
                newVersion = `v${(num + 0.1).toFixed(1)}`;
            }
        }

        const merged: EndpointContract = {
            ...(existing || {}),
            ...newContract,
            route: route,
            version: newVersion,
            status: 'IN_SYNC'
        } as EndpointContract;

        currentStore.endpoints[route] = merged;
        currentStore.lastSyncTimestamp = new Date().toISOString();

        try {
            const dir = path.dirname(this.contractsFilePath);
            if (!fs.existsSync(dir)) {
                fs.mkdirSync(dir, { recursive: true });
            }
            fs.writeFileSync(this.contractsFilePath, JSON.stringify(currentStore, null, 2), 'utf-8');
            this.store = currentStore;
            this.onBaselineChangedEmitter.fire(currentStore);
            return true;
        } catch (err) {
            console.error('[CodeScout] Failed to save contracts.json:', err);
            return false;
        }
    }

    private setupWatcher() {
        const watcher = vscode.workspace.createFileSystemWatcher('**/.codescout/contracts.json');
        watcher.onDidChange((e) => {
            this.contractsFilePath = e.fsPath;
            this.loadBaseline();
        });
        watcher.onDidCreate((e) => {
            this.contractsFilePath = e.fsPath;
            this.loadBaseline();
        });
    }
}
