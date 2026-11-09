using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace CodeScout.Core.Models
{
    public static class InvariantRules
    {
        public const string RouteMutation = "CS-ERR-001";
        public const string HttpVerbShift = "CS-ERR-002";
        public const string RequiredParameterRemoved = "CS-ERR-003";
        public const string ParameterTypeShift = "CS-ERR-004";
        public const string NullabilityStrictened = "CS-ERR-005";
        public const string DtoFieldRemoved = "CS-ERR-006";
        public const string ReturnTypeDrift = "CS-ERR-007";
    }

    public enum InvariantSeverity
    {
        Critical,
        Breaking,
        Warning,
        Info
    }

    public class InvariantViolation
    {
        [JsonPropertyName("ruleId")]
        public string RuleId { get; set; } = string.Empty;

        [JsonPropertyName("severity")]
        public string Severity { get; set; } = "Breaking"; // Critical, Breaking, Warning

        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("summary")]
        public string Summary { get; set; } = string.Empty;

        [JsonPropertyName("propertyName")]
        public string PropertyName { get; set; } = string.Empty;

        [JsonPropertyName("baselineValue")]
        public string BaselineValue { get; set; } = string.Empty;

        [JsonPropertyName("candidateValue")]
        public string CandidateValue { get; set; } = string.Empty;

        [JsonPropertyName("line")]
        public int Line { get; set; } = 1;

        [JsonPropertyName("blastRadiusWarning")]
        public string BlastRadiusWarning { get; set; } = string.Empty;

        [JsonPropertyName("remedy")]
        public string Remedy { get; set; } = string.Empty;

        [JsonPropertyName("impactedConsumers")]
        public List<string> ImpactedConsumers { get; set; } = new();
    }

    public class ValidationResult
    {
        [JsonPropertyName("hasViolation")]
        public bool HasViolation { get; set; }

        [JsonPropertyName("isSynchronized")]
        public bool IsSynchronized { get; set; } = true;

        [JsonPropertyName("message")]
        public string Message { get; set; } = "Invariants verified.";

        [JsonPropertyName("executionTimeMs")]
        public long ExecutionTimeMs { get; set; }

        [JsonPropertyName("violations")]
        public List<InvariantViolation> Violations { get; set; } = new();

        [JsonPropertyName("impactedServices")]
        public List<string> ImpactedServices { get; set; } = new();

        [JsonPropertyName("activeRoute")]
        public string ActiveRoute { get; set; } = string.Empty;

        [JsonPropertyName("gitDriftWarning")]
        public string? GitDriftWarning { get; set; }
    }
}
