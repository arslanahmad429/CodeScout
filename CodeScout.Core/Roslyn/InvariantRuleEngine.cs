using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using CodeScout.Core.Models;

namespace CodeScout.Core.Roslyn
{
    public interface IInvariantRuleEngine
    {
        ValidationResult EvaluateContractDelta(EndpointContract baseline, EndpointContract candidate, List<ConsumerDependency> consumers);
    }

    public class InvariantRuleEngine : IInvariantRuleEngine
    {
        public ValidationResult EvaluateContractDelta(EndpointContract baseline, EndpointContract candidate, List<ConsumerDependency> consumers)
        {
            var stopwatch = Stopwatch.StartNew();
            var result = new ValidationResult
            {
                ActiveRoute = baseline.Route
            };

            var impactedConsumers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Filter consumers registered to this route
            var routeConsumers = consumers
                .Where(c => c.ProducerEndpointRoute.Equals(baseline.Route, StringComparison.OrdinalIgnoreCase))
                .ToList();

            // -------------------------------------------------------------
            // Rule 1: CS-ERR-001 - Route Pattern Mutation
            // Evaluated only when inspecting Controller actions, not pure DTOs
            // -------------------------------------------------------------
            if (!string.IsNullOrWhiteSpace(candidate.ActionName) &&
                !string.IsNullOrWhiteSpace(candidate.Route) &&
                !string.IsNullOrWhiteSpace(baseline.Route) &&
                !candidate.Route.Equals(baseline.Route, StringComparison.OrdinalIgnoreCase))
            {
                var affected = routeConsumers.Select(c => c.ConsumerServiceName).ToList();
                foreach (var a in affected) impactedConsumers.Add(a);

                result.Violations.Add(new InvariantViolation
                {
                    RuleId = InvariantRules.RouteMutation,
                    Severity = "Critical",
                    Title = "Route Pattern Mutation",
                    Summary = $"Endpoint path altered from '{baseline.Route}' to '{candidate.Route}'.",
                    PropertyName = "Route",
                    BaselineValue = baseline.Route,
                    CandidateValue = candidate.Route,
                    Line = 1,
                    BlastRadiusWarning = "All external API callers and gateways will receive HTTP 404 Not Found.",
                    Remedy = $"Maintain '{baseline.Route}' or create a versioned controller route (e.g., /api/v2/...).",
                    ImpactedConsumers = affected
                });
            }

            // -------------------------------------------------------------
            // Rule 2: CS-ERR-002 - HTTP Verb Shift
            // Evaluated only when inspecting Controller actions, not pure DTOs
            // -------------------------------------------------------------
            if (!string.IsNullOrWhiteSpace(candidate.ActionName) &&
                !string.IsNullOrWhiteSpace(candidate.HttpMethod) &&
                !string.IsNullOrWhiteSpace(baseline.HttpMethod) &&
                !candidate.HttpMethod.Equals(baseline.HttpMethod, StringComparison.OrdinalIgnoreCase))
            {
                var affected = routeConsumers.Select(c => c.ConsumerServiceName).ToList();
                foreach (var a in affected) impactedConsumers.Add(a);

                result.Violations.Add(new InvariantViolation
                {
                    RuleId = InvariantRules.HttpVerbShift,
                    Severity = "Critical",
                    Title = "HTTP Verb Mutation",
                    Summary = $"HTTP action method changed from '{baseline.HttpMethod}' to '{candidate.HttpMethod}'.",
                    PropertyName = "HttpMethod",
                    BaselineValue = baseline.HttpMethod,
                    CandidateValue = candidate.HttpMethod,
                    Line = 1,
                    BlastRadiusWarning = $"Callers invoking {baseline.HttpMethod} will be rejected with HTTP 405 Method Not Allowed.",
                    Remedy = $"Preserve [Http{baseline.HttpMethod}] or annotate method to support both verbs simultaneously.",
                    ImpactedConsumers = affected
                });
            }

            // -------------------------------------------------------------
            // Rule 3: CS-ERR-003 - Required Parameter Deletion
            // -------------------------------------------------------------
            foreach (var baseParam in baseline.Parameters.Values)
            {
                if (!baseParam.IsOptional && !candidate.Parameters.ContainsKey(baseParam.Name))
                {
                    var affected = routeConsumers
                        .Where(c => c.RequiredFields.Contains(baseParam.Name, StringComparer.OrdinalIgnoreCase))
                        .Select(c => c.ConsumerServiceName)
                        .ToList();

                    foreach (var a in affected) impactedConsumers.Add(a);

                    result.Violations.Add(new InvariantViolation
                    {
                        RuleId = InvariantRules.RequiredParameterRemoved,
                        Severity = "Breaking",
                        Title = "Required Parameter Removed",
                        Summary = $"Action parameter '{baseParam.Name}' ({baseParam.Type}) was deleted.",
                        PropertyName = baseParam.Name,
                        BaselineValue = $"{baseParam.Type} {baseParam.Name}",
                        CandidateValue = "(deleted)",
                        Line = baseParam.LineNumber,
                        BlastRadiusWarning = "Downstream services providing this parameter will fail argument binding.",
                        Remedy = $"Keep '{baseParam.Name}' or mark as optional with a default value: {baseParam.Type}? {baseParam.Name} = null.",
                        ImpactedConsumers = affected
                    });
                }
            }

            // -------------------------------------------------------------
            // Rule 4: CS-ERR-004 - Parameter Type Shift
            // -------------------------------------------------------------
            foreach (var candParam in candidate.Parameters.Values)
            {
                if (baseline.Parameters.TryGetValue(candParam.Name, out var baseParam))
                {
                    if (!candParam.Type.Equals(baseParam.Type, StringComparison.OrdinalIgnoreCase))
                    {
                        var affected = routeConsumers
                            .Where(c => c.RequiredFields.Contains(candParam.Name, StringComparer.OrdinalIgnoreCase))
                            .Select(c => c.ConsumerServiceName)
                            .ToList();

                        foreach (var a in affected) impactedConsumers.Add(a);

                        result.Violations.Add(new InvariantViolation
                        {
                            RuleId = InvariantRules.ParameterTypeShift,
                            Severity = "Breaking",
                            Title = "Parameter Type Shift",
                            Summary = $"Parameter '{candParam.Name}' mutated from '{baseParam.Type}' to '{candParam.Type}'.",
                            PropertyName = candParam.Name,
                            BaselineValue = baseParam.Type,
                            CandidateValue = candParam.Type,
                            Line = candParam.LineNumber,
                            BlastRadiusWarning = "Serialization parsing failures: callers supplying baseline format will be rejected with HTTP 400 Bad Request.",
                            Remedy = $"Restore type '{baseParam.Type}' or introduce a separate overload endpoint.",
                            ImpactedConsumers = affected
                        });
                    }
                }
            }

            // -------------------------------------------------------------
            // Rule 6: CS-ERR-006 - DTO Field Removed / Renamed
            // -------------------------------------------------------------
            foreach (var baseProp in baseline.Properties.Values)
            {
                if (!candidate.Properties.ContainsKey(baseProp.Name))
                {
                    var affected = routeConsumers
                        .Where(c => c.RequiredFields.Contains(baseProp.Name, StringComparer.OrdinalIgnoreCase))
                        .Select(c => c.ConsumerServiceName)
                        .ToList();

                    foreach (var a in affected) impactedConsumers.Add(a);

                    result.Violations.Add(new InvariantViolation
                    {
                        RuleId = InvariantRules.DtoFieldRemoved,
                        Severity = "Critical",
                        Title = "DTO Property Deletion",
                        Summary = $"Contract property '{baseProp.Name}' ({baseProp.Type}) removed from '{baseline.DtoName}'.",
                        PropertyName = baseProp.Name,
                        BaselineValue = baseProp.Type,
                        CandidateValue = "(deleted)",
                        Line = baseProp.LineNumber,
                        BlastRadiusWarning = "Downstream consumer JSON deserializers will encounter missing payload keys, triggering NullReference crashes.",
                        Remedy = $"Restore '{baseProp.Name}' or mark with [Obsolete] while maintaining backwards compatibility.",
                        ImpactedConsumers = affected
                    });
                }
            }

            // -------------------------------------------------------------
            // Rule 5: CS-ERR-005 - Nullability Strictened & Property Type Mutation
            // -------------------------------------------------------------
            foreach (var candProp in candidate.Properties.Values)
            {
                if (baseline.Properties.TryGetValue(candProp.Name, out var baseProp))
                {
                    // Type Mutation on DTO property
                    if (!candProp.Type.Equals(baseProp.Type, StringComparison.OrdinalIgnoreCase))
                    {
                        var affected = routeConsumers
                            .Where(c => c.RequiredFields.Contains(candProp.Name, StringComparer.OrdinalIgnoreCase))
                            .Select(c => c.ConsumerServiceName)
                            .ToList();

                        foreach (var a in affected) impactedConsumers.Add(a);

                        result.Violations.Add(new InvariantViolation
                        {
                            RuleId = InvariantRules.ParameterTypeShift,
                            Severity = "Breaking",
                            Title = "DTO Property Type Mutation",
                            Summary = $"Property '{candProp.Name}' changed from '{baseProp.Type}' to '{candProp.Type}'.",
                            PropertyName = candProp.Name,
                            BaselineValue = baseProp.Type,
                            CandidateValue = candProp.Type,
                            Line = candProp.LineNumber,
                            BlastRadiusWarning = "JSON deserialization crash: consumer clients expect original primitive schema.",
                            Remedy = $"Retain '{baseProp.Type}' or introduce a new additive property (e.g., {candProp.Name}V2).",
                            ImpactedConsumers = affected
                        });
                    }
                    // Nullability collapse: Optional -> Required
                    else if (baseProp.IsNullable && !candProp.IsNullable)
                    {
                        var affected = routeConsumers
                            .Where(c => c.RequiredFields.Contains(candProp.Name, StringComparer.OrdinalIgnoreCase))
                            .Select(c => c.ConsumerServiceName)
                            .ToList();

                        foreach (var a in affected) impactedConsumers.Add(a);

                        result.Violations.Add(new InvariantViolation
                        {
                            RuleId = InvariantRules.NullabilityStrictened,
                            Severity = "Warning",
                            Title = "Nullability Strictened",
                            Summary = $"Formerly nullable field '{candProp.Name}' is now strictly non-nullable.",
                            PropertyName = candProp.Name,
                            BaselineValue = $"{baseProp.Type}?",
                            CandidateValue = candProp.Type,
                            Line = candProp.LineNumber,
                            BlastRadiusWarning = "Clients omitting this field will now receive 422 Unprocessable Entity or validation errors.",
                            Remedy = $"Keep nullability ({candProp.Type}?) to preserve compatibility with existing callers.",
                            ImpactedConsumers = affected
                        });
                    }
                }
            }

            stopwatch.Stop();

            result.HasViolation = result.Violations.Count > 0;
            result.ImpactedServices = impactedConsumers.ToList();
            result.IsSynchronized = !result.HasViolation;
            result.ExecutionTimeMs = stopwatch.ElapsedMilliseconds;

            if (result.HasViolation)
            {
                result.Message = $"🚨 Architectural Invariant Breached! {result.Violations.Count} violation(s) detected affecting {result.ImpactedServices.Count} consumer service(s).";
            }
            else
            {
                result.Message = "✅ Contract Invariants Satisfied: Active buffer is in 100% verified harmony with registered consumers.";
            }

            return result;
        }
    }
}
