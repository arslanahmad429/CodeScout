using System.Collections.Generic;
using CodeScoutWeb.Models;

namespace CodeScoutWeb.Services
{
    public static class DiagnosticMessageFactory
    {
        public static ViolationAlert CreateAlert(
            ViolationType type,
            string propertyName,
            string oldType,
            string newType,
            int line,
            string className,
            List<string> impactedConsumers)
        {
            var consumersText = impactedConsumers.Count > 0
                ? string.Join(", ", impactedConsumers)
                : "None (Internal change)";

            switch (type)
            {
                case ViolationType.FieldRemoved:
                    return new ViolationAlert
                    {
                        Line = line,
                        PropertyName = propertyName,
                        ViolationType = type,
                        OldType = oldType,
                        NewType = "none",
                        Severity = "FATAL_CRASH",
                        Title = $"🚨 Breaking Change: Property '{propertyName}' Removed",
                        Summary = $"The field '{propertyName}' ({oldType}) was deleted or renamed in '{className}'.",
                        BlastRadiusWarning = $"💥 FATAL CRASH: {impactedConsumers.Count} downstream consumer(s) [{consumersText}] depend strictly on this property.",
                        Remedy = $"Restore '{propertyName}', mark it with [Obsolete/Deprecated], or synchronize consumer contracts before promoting.",
                        AffectedServices = impactedConsumers
                    };

                case ViolationType.TypeMutation:
                    return new ViolationAlert
                    {
                        Line = line,
                        PropertyName = propertyName,
                        ViolationType = type,
                        OldType = oldType,
                        NewType = newType,
                        Severity = "DESERIALIZATION_FAILURE",
                        Title = $"⚠️ Type Incompatibility: '{propertyName}' Mutated",
                        Summary = $"Type of '{propertyName}' changed from '{oldType}' to '{newType}' in '{className}'.",
                        BlastRadiusWarning = $"💥 CLIENT FAILURE: [{consumersText}] will fail to deserialize JSON response expecting primitive '{oldType}'.",
                        Remedy = $"Revert type to '{oldType}' or increment API version tag to v2.0.",
                        AffectedServices = impactedConsumers
                    };

                case ViolationType.NullabilityStrictened:
                    return new ViolationAlert
                    {
                        Line = line,
                        PropertyName = propertyName,
                        ViolationType = type,
                        OldType = $"{oldType}?",
                        NewType = newType,
                        Severity = "VALIDATION_REJECTION",
                        Title = $"⚠️ Nullability Constraint: '{propertyName}' is Now Required",
                        Summary = $"Field '{propertyName}' was changed from optional ({oldType}?) to required ({newType}).",
                        BlastRadiusWarning = $"💥 HTTP 400 ERROR: Requests from [{consumersText}] omitting this field will be rejected.",
                        Remedy = $"Maintain '{propertyName}' as optional for backward compatibility.",
                        AffectedServices = impactedConsumers
                    };

                default:
                    return new ViolationAlert
                    {
                        Line = line,
                        PropertyName = propertyName,
                        ViolationType = type,
                        Severity = "WARNING",
                        Title = $"Contract Deviation on '{propertyName}'",
                        Summary = $"Deviation detected on property '{propertyName}'.",
                        BlastRadiusWarning = $"Consumers: {consumersText}",
                        Remedy = "Review contract before publishing.",
                        AffectedServices = impactedConsumers
                    };
            }
        }
    }
}
