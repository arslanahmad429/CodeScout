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
exports.ContractStoreManager = void 0;
const vscode = __importStar(require("vscode"));
const fs = __importStar(require("fs"));
const path = __importStar(require("path"));
class ContractStoreManager {
    constructor() {
        this.store = null;
        this.contractsFilePath = null;
        this.onBaselineChangedEmitter = new vscode.EventEmitter();
        this.onBaselineChanged = this.onBaselineChangedEmitter.event;
        this.discoverContractsFile();
        this.setupWatcher();
    }
    discoverContractsFile(fromDocumentUri) {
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
                if (parent === currentDir)
                    break;
                currentDir = parent;
            }
        }
        // Strategy 2: Check workspace folders and common subdirectories
        if (vscode.workspace.workspaceFolders && vscode.workspace.workspaceFolders.length > 0) {
            for (const folder of vscode.workspace.workspaceFolders) {
                const root = folder.uri.fsPath;
                const candidates = [];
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
    loadBaseline() {
        if (!this.contractsFilePath || !fs.existsSync(this.contractsFilePath)) {
            return null;
        }
        try {
            const raw = fs.readFileSync(this.contractsFilePath, 'utf-8');
            this.store = JSON.parse(raw);
            this.onBaselineChangedEmitter.fire(this.store);
            return this.store;
        }
        catch (err) {
            console.error('[CodeScout] Failed to parse contracts.json:', err);
            return null;
        }
    }
    getStore() {
        if (!this.store) {
            this.discoverContractsFile();
            this.loadBaseline();
        }
        return this.store;
    }
    getContractsFilePath() {
        return this.contractsFilePath;
    }
    getContractForDto(dtoName) {
        const currentStore = this.getStore();
        if (!currentStore || !currentStore.endpoints)
            return null;
        for (const route in currentStore.endpoints) {
            const ep = currentStore.endpoints[route];
            if (ep.dtoName && ep.dtoName.toLowerCase() === dtoName.toLowerCase()) {
                return ep;
            }
        }
        return null;
    }
    promoteContract(route, newContract, bumpVersion = true) {
        const currentStore = this.getStore();
        if (!currentStore || !this.contractsFilePath)
            return false;
        const existing = currentStore.endpoints[route];
        let newVersion = existing ? existing.version : 'v1.0';
        if (bumpVersion && existing) {
            const match = existing.version.match(/v?(\d+\.?\d*)/);
            if (match) {
                const num = parseFloat(match[1]);
                newVersion = `v${(num + 0.1).toFixed(1)}`;
            }
        }
        const merged = {
            ...(existing || {}),
            ...newContract,
            route: route,
            version: newVersion,
            status: 'IN_SYNC'
        };
        currentStore.endpoints[route] = merged;
        currentStore.lastSyncTimestamp = new Date().toISOString();
        try {
            const dir = path.dirname(this.contractsFilePath);
            if (!fs.existsSync(dir)) {
                fs.mkdirSync(dir, { recursive: true });
            }
            const data = JSON.stringify(currentStore, null, 2);
            fs.writeFileSync(this.contractsFilePath, data, 'utf-8');
            // Mirror save to both contract.json and contracts.json
            const companionPath = path.basename(this.contractsFilePath) === 'contract.json'
                ? path.join(dir, 'contracts.json')
                : path.join(dir, 'contract.json');
            fs.writeFileSync(companionPath, data, 'utf-8');
            this.store = currentStore;
            this.onBaselineChangedEmitter.fire(currentStore);
            return true;
        }
        catch (err) {
            console.error('[CodeScout] Failed to save contract baseline:', err);
            return false;
        }
    }
    setupWatcher() {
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
exports.ContractStoreManager = ContractStoreManager;
//# sourceMappingURL=contractStore.js.map