import * as vscode from 'vscode';
import * as fs from 'fs';
import * as path from 'path';
import { ContractStore, EndpointContract, PropertyDef } from './types';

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
        const fileNames = ['contract.json', 'contracts.json'];

        // Strategy 1: Walk upwards from the active text document (if provided)
        if (fromDocumentUri && fromDocumentUri.scheme === 'file') {
            let currentDir = path.dirname(fromDocumentUri.fsPath);
            for (let i = 0; i < 6; i++) {
                for (const name of fileNames) {
                    const candidate = path.join(currentDir, '.codescout', name);
                    if (fs.existsSync(candidate)) {
                        this.contractsFilePath = candidate;
                        this.loadBaseline();
                        return candidate;
                    }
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
                const candidates: string[] = [];
                for (const name of fileNames) {
                    candidates.push(path.join(root, '.codescout', name));
                    candidates.push(path.join(root, 'CodeScout', '.codescout', name));
                    candidates.push(path.join(root, 'codescout', '.codescout', name));
                }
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
        vscode.workspace.findFiles('**/.codescout/contract*.json', '**/node_modules/**', 2).then((files) => {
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

            // If store has 0 endpoints, automatically discover workspace models
            if (!this.store.endpoints || Object.keys(this.store.endpoints).length === 0) {
                this.autoDiscoverWorkspaceContracts();
            }

            return this.store;
        } catch (err) {
            console.error('[CodeScout] Failed to parse contract baseline:', err);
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

        return this.saveStoreToDisk(currentStore);
    }

    public saveStoreToDisk(storeToSave: ContractStore): boolean {
        if (!this.contractsFilePath) return false;

        try {
            const dir = path.dirname(this.contractsFilePath);
            if (!fs.existsSync(dir)) {
                fs.mkdirSync(dir, { recursive: true });
            }
            const data = JSON.stringify(storeToSave, null, 2);
            fs.writeFileSync(this.contractsFilePath, data, 'utf-8');

            // Mirror save to both contract.json and contracts.json
            const companionPath = path.basename(this.contractsFilePath) === 'contract.json'
                ? path.join(dir, 'contracts.json')
                : path.join(dir, 'contract.json');
            fs.writeFileSync(companionPath, data, 'utf-8');

            this.store = storeToSave;
            this.onBaselineChangedEmitter.fire(storeToSave);
            return true;
        } catch (err) {
            console.error('[CodeScout] Failed to save contract baseline:', err);
            return false;
        }
    }

    public extractMembers(text: string): { [name: string]: PropertyDef } {
        const members: { [name: string]: PropertyDef } = {};
        const lines = text.split(/\r?\n/);
        const keywords = new Set([
            'return', 'throw', 'using', 'namespace', 'class', 'struct', 'interface', 'enum',
            'record', 'if', 'else', 'while', 'for', 'foreach', 'switch', 'case', 'break',
            'continue', 'default', 'new', 'public', 'private', 'protected', 'internal',
            'static', 'void', 'async', 'await', 'get', 'set', 'init', 'true', 'false', 'null'
        ]);

        for (let i = 0; i < lines.length; i++) {
            const line = lines[i].trim();
            if (!line || line.startsWith('//') || line.startsWith('/*') || line.startsWith('*')) {
                continue;
            }

            // 1. Property: [access] [mods] <Type> <Name> { ... } or => ...
            const propMatch = line.match(/^(?:public|private|protected|internal)?\s*(?:(?:virtual|override|required|new|readonly|static)\s+)*([A-Za-z0-9_<>?\[\], ]+?)\s+([A-Za-z0-9_]+)\s*(?:\{|=>)/);
            if (propMatch) {
                const pType = propMatch[1].trim();
                const pName = propMatch[2].trim();
                if (!keywords.has(pType.toLowerCase()) && !keywords.has(pName.toLowerCase()) && !line.includes(`(${pName}`) && !line.includes(`${pName}(`)) {
                    members[pName] = {
                        name: pName,
                        type: pType,
                        isNullable: pType.includes('?'),
                        lineNumber: i + 1
                    };
                    continue;
                }
            }

            // 2. Field / Variable: [access] [mods] <Type> <Name> [= ...]; or ;
            const varMatch = line.match(/^(?:public|private|protected|internal)?\s*(?:(?:readonly|static|volatile|const)\s+)*([A-Za-z0-9_<>?\[\]]+)\s+([A-Za-z0-9_]+)\s*(?:=[\s\S]*?;|;)/);
            if (varMatch) {
                const vType = varMatch[1].trim();
                const vName = varMatch[2].trim();
                if (!keywords.has(vType.toLowerCase()) && !keywords.has(vName.toLowerCase()) && !line.includes(`(${vName}`) && !line.includes(`${vName}(`)) {
                    members[vName] = {
                        name: vName,
                        type: vType,
                        isNullable: vType.includes('?'),
                        lineNumber: i + 1
                    };
                }
            }
        }

        return members;
    }

    public async autoDiscoverWorkspaceContracts(): Promise<number> {
        if (!vscode.workspace.workspaceFolders || vscode.workspace.workspaceFolders.length === 0) {
            return 0;
        }

        const currentStore = this.getStore();
        if (!currentStore || !this.contractsFilePath) return 0;

        let discoveredCount = 0;
        const files = await vscode.workspace.findFiles('**/*.cs', '**/{bin,obj,.git,node_modules,out}/**', 100);

        for (const file of files) {
            try {
                const content = fs.readFileSync(file.fsPath, 'utf-8');
                const classMatch = content.match(/\b(?:class|record|struct|interface)\s+([A-Za-z0-9_]+)\b/);
                const className = classMatch ? classMatch[1] : path.basename(file.fsPath, '.cs');
                if (!className || ['AssemblyInfo', 'ApplicationDbContext', 'ErrorViewModel'].includes(className)) {
                    continue;
                }

                const route = `/api/${className.toLowerCase()}`;
                if (currentStore.endpoints[route]) continue;

                // Extract all members (variables and properties)
                const members = this.extractMembers(content);

                if (Object.keys(members).length > 0) {
                    currentStore.endpoints[route] = {
                        route: route,
                        httpMethod: 'POST',
                        serviceName: `${className}Service`,
                        controllerName: className,
                        actionName: 'Post',
                        dtoName: className,
                        returnType: 'IActionResult',
                        version: 'v1.0',
                        rawCode: content,
                        parameters: {},
                        properties: members,
                        impactedConsumers: [`${className}ConsumerModule`],
                        status: 'IN_SYNC'
                    };
                    discoveredCount++;
                }
            } catch {
                // Ignore read errors
            }
        }

        if (discoveredCount > 0) {
            currentStore.lastSyncTimestamp = new Date().toISOString();
            this.saveStoreToDisk(currentStore);
        }

        return discoveredCount;
    }

    private setupWatcher() {
        const watcher = vscode.workspace.createFileSystemWatcher('**/.codescout/contract*.json');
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
