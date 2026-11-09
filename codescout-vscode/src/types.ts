export interface PropertyDef {
    name: string;
    type: string;
    isNullable: boolean;
    lineNumber: number;
}

export interface ParameterDef {
    name: string;
    type: string;
    source: string;
    isOptional: boolean;
    lineNumber: number;
}

export interface ConsumerDependency {
    consumerServiceName: string;
    producerEndpointRoute: string;
    producerDtoName: string;
    requiredProperties: string[];
    failureMode: string;
    isBreaking: boolean;
}

export interface EndpointContract {
    route: string;
    httpMethod: string;
    serviceName: string;
    controllerName: string;
    actionName: string;
    dtoName: string;
    returnType: string;
    version: string;
    rawCode: string;
    parameters: { [key: string]: ParameterDef };
    properties: { [key: string]: PropertyDef };
    impactedConsumers: string[];
    status: string;
}

export interface ContractStore {
    schemaVersion: string;
    projectName: string;
    lastSyncTimestamp: string;
    endpoints: { [route: string]: EndpointContract };
    consumerTopology: ConsumerDependency[];
}

export interface InvariantViolation {
    ruleId: string;
    severity: string;
    title: string;
    summary: string;
    propertyName: string;
    line: number;
    blastRadiusWarning: string;
    remedy: string;
    impactedConsumers: string[];
}

export interface ValidationResult {
    activeRoute: string;
    hasViolation: boolean;
    violations: InvariantViolation[];
    impactedServices: string[];
    gitDriftWarning?: string;
}
