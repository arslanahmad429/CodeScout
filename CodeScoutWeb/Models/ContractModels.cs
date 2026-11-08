using System.Collections.Generic;

namespace CodeScoutWeb.Models
{
    public class Project
    {
        public string ProjectId { get; set; } = "ECommerce_Core";
        public string Name { get; set; } = "E-Commerce Core Microservices";
        public string ApiKey { get; set; } = "scout_live_891274bc";
    }

    public class PropertyDef
    {
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public bool IsNullable { get; set; }
        public int LineNumber { get; set; }
    }

    public class EndpointContract
    {
        public string Route { get; set; } = string.Empty;
        public string ServiceName { get; set; } = string.Empty;
        public string DtoName { get; set; } = string.Empty;
        public string RawCode { get; set; } = string.Empty;
        public Dictionary<string, PropertyDef> Properties { get; set; } = new(System.StringComparer.OrdinalIgnoreCase);
        public string Version { get; set; } = "v1.0";
        public string LastUpdated { get; set; } = "2026-11-05 14:30";
    }

    public class ConsumerDependency
    {
        public string ConsumerServiceName { get; set; } = string.Empty;
        public string ProducerEndpointRoute { get; set; } = string.Empty;
        public List<string> RequiredFields { get; set; } = new();
        public string Severity { get; set; } = "FATAL_CRASH";
        public string FailureReason { get; set; } = string.Empty;
    }

    public enum ViolationType
    {
        FieldRemoved,
        TypeMutation,
        NullabilityStrictened,
        FieldRenamed
    }

    public class ViolationAlert
    {
        public int Line { get; set; }
        public string PropertyName { get; set; } = string.Empty;
        public ViolationType ViolationType { get; set; }
        public string OldType { get; set; } = string.Empty;
        public string NewType { get; set; } = string.Empty;
        public string Severity { get; set; } = "CRITICAL";
        public string Title { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public string BlastRadiusWarning { get; set; } = string.Empty;
        public string Remedy { get; set; } = string.Empty;
        public List<string> AffectedServices { get; set; } = new();
    }

    public class ValidationRequest
    {
        public string ProjectId { get; set; } = "ECommerce_Core";
        public string ServiceName { get; set; } = "OrderService";
        public string Route { get; set; } = "/api/orders/checkout";
        public string Language { get; set; } = "csharp";
        public string CodeText { get; set; } = string.Empty;
        public string FilePath { get; set; } = "OrderDto.cs";
    }

    public class ValidationResult
    {
        public bool HasViolation { get; set; }
        public List<ViolationAlert> Violations { get; set; } = new();
        public List<string> ImpactedServices { get; set; } = new();
        public bool IsSynchronized { get; set; }
        public string Message { get; set; } = string.Empty;
        public long ExecutionTimeMs { get; set; }
    }

    public class ApproveContractRequest
    {
        public string ProjectId { get; set; } = "ECommerce_Core";
        public string ServiceName { get; set; } = "OrderService";
        public string Route { get; set; } = "/api/orders/checkout";
        public string NewCodeText { get; set; } = string.Empty;
        public string ApprovedBy { get; set; } = "Developer";
    }

    public class EndpointAuditSummary
    {
        public string Route { get; set; } = string.Empty;
        public string ServiceName { get; set; } = string.Empty;
        public string DtoName { get; set; } = string.Empty;
        public string Status { get; set; } = "IN_SYNC"; // IN_SYNC, BROKEN, WARNING
        public string Version { get; set; } = "v1.0";
        public List<string> Violations { get; set; } = new();
        public List<string> ImpactedConsumers { get; set; } = new();
    }

    public class ProjectAuditReport
    {
        public string ProjectName { get; set; } = "E-Commerce Core Microservices";
        public int ScannedEndpointsCount { get; set; }
        public int InSyncCount { get; set; }
        public int BrokenCount { get; set; }
        public int IntegrityScore { get; set; }
        public List<EndpointAuditSummary> Endpoints { get; set; } = new();
    }
}
