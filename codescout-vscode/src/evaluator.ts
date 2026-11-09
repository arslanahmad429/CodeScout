import * as vscode from 'vscode';
import * as http from 'http';
import { ContractStore, EndpointContract, InvariantViolation, ValidationResult, PropertyDef } from './types';

export class InvariantEvaluator {
    constructor(private serverUrl: string = 'http://localhost:5055') {}

    public async evaluateDocument(document: vscode.TextDocument, baselineStore: ContractStore | null): Promise<ValidationResult> {
        const text = document.getText();
        const config = vscode.workspace.getConfiguration('codescout');
        const customUrl = config.get<string>('serverUrl') || this.serverUrl;

        // 1. Try Roslyn Server API first if available
        try {
            const apiResult = await this.queryRoslynApi(customUrl, text);
            if (apiResult) {
                return apiResult;
            }
        } catch {
            // Roslyn server offline, fall back to native offline parser
        }

        // 2. Offline Static Invariant Parser
        return this.evaluateOffline(document, text, baselineStore);
    }

    private queryRoslynApi(url: string, codeText: string): Promise<ValidationResult | null> {
        return new Promise((resolve) => {
            const payload = JSON.stringify({
                route: '/api/orders/checkout',
                codeText: codeText
            });

            const parsed = new URL(`${url}/api/codescout/validate-draft`);
            const req = http.request(
                {
                    hostname: parsed.hostname,
                    port: parsed.port,
                    path: parsed.pathname,
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/json',
                        'Content-Length': Buffer.byteLength(payload)
                    },
                    timeout: 400
                },
                (res) => {
                    if (res.statusCode !== 200) {
                        return resolve(null);
                    }
                    let data = '';
                    res.on('data', (chunk) => (data += chunk));
                    res.on('end', () => {
                        try {
                            const json = JSON.parse(data) as ValidationResult;
                            resolve(json);
                        } catch {
                            resolve(null);
                        }
                    });
                }
            );

            req.on('error', () => resolve(null));
            req.on('timeout', () => {
                req.destroy();
                resolve(null);
            });
            req.write(payload);
            req.end();
        });
    }

    private evaluateOffline(document: vscode.TextDocument, text: string, store: ContractStore | null): ValidationResult {
        const result: ValidationResult = {
            activeRoute: '/api/orders/checkout',
            hasViolation: false,
            violations: [],
            impactedServices: []
        };

        if (!store || !store.endpoints) {
            return result;
        }

        // Detect DTO class in document
        const classMatch = text.match(/\bclass\s+([A-Za-z0-9_]+)\b/);
        if (!classMatch) return result;

        const className = classMatch[1];
        let baselineEndpoint: EndpointContract | null = null;

        for (const r in store.endpoints) {
            if (store.endpoints[r].dtoName === className) {
                baselineEndpoint = store.endpoints[r];
                break;
            }
        }

        if (!baselineEndpoint) return result;

        result.activeRoute = baselineEndpoint.route;

        // Parse properties in the document
        // public <type> <name> { get; set; }
        const propRegex = /public\s+([A-Za-z0-9_<>?]+)\s+([A-Za-z0-9_]+)\s*\{\s*get;\s*set;\s*\}/g;
        const candidateProps: { [name: string]: { type: string; line: number } } = {};
        let match: RegExpExecArray | null;

        while ((match = propRegex.exec(text)) !== null) {
            const pType = match[1];
            const pName = match[2];
            const pos = document.positionAt(match.index);
            candidateProps[pName] = { type: pType, line: pos.line + 1 };
        }

        // Check against baseline properties
        for (const propName in baselineEndpoint.properties) {
            const baseProp = baselineEndpoint.properties[propName];

            // 1. Property Deletion / Renaming (CS-ERR-004)
            if (!candidateProps[propName]) {
                const affected = baselineEndpoint.impactedConsumers || [];
                affected.forEach((s) => {
                    if (!result.impactedServices.includes(s)) result.impactedServices.push(s);
                });

                result.hasViolation = true;
                result.violations.push({
                    ruleId: 'CS-ERR-004',
                    severity: 'Critical',
                    title: 'DTO Property Removal',
                    summary: `Property '${propName}' was deleted or renamed in '${className}'.`,
                    propertyName: propName,
                    line: baseProp.lineNumber || 1,
                    blastRadiusWarning: `Downstream consumers (${affected.join(', ')}) will encounter missing field errors.`,
                    remedy: `Retain '${propName}' and mark with [Obsolete] if retiring.`,
                    impactedConsumers: affected
                });
            } else {
                const candProp = candidateProps[propName];

                // 2. Property Mutation (CS-ERR-002)
                if (candProp.type !== baseProp.type) {
                    const affected = baselineEndpoint.impactedConsumers || [];
                    affected.forEach((s) => {
                        if (!result.impactedServices.includes(s)) result.impactedServices.push(s);
                    });

                    result.hasViolation = true;
                    result.violations.push({
                        ruleId: 'CS-ERR-002',
                        severity: 'Critical',
                        title: 'Property Type Mutation',
                        summary: `Property '${propName}' changed type from '${baseProp.type}' to '${candProp.type}'.`,
                        propertyName: propName,
                        line: candProp.line,
                        blastRadiusWarning: `Downstream consumers (${affected.join(', ')}) will crash with type deserialization mismatch.`,
                        remedy: `Preserve '${baseProp.type} ${propName}'. Create a new property name if a different type is needed.`,
                        impactedConsumers: affected
                    });
                }
            }
        }

        return result;
    }
}
