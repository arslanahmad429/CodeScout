using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using CodeScoutWeb.Models;

namespace CodeScoutWeb.Services
{
    public interface IContractDiffEngine
    {
        ValidationResult ValidateCandidate(string route, string candidateCode);
        ProjectAuditReport RunFullAudit();
    }

    public class ContractDiffEngine : IContractDiffEngine
    {
        private readonly IAstParserService _astParser;
        private readonly IContractRegistryService _registry;

        public ContractDiffEngine(IAstParserService astParser, IContractRegistryService registry)
        {
            _astParser = astParser;
            _registry = registry;
        }

        public ValidationResult ValidateCandidate(string route, string candidateCode)
        {
            var stopwatch = Stopwatch.StartNew();
            var result = new ValidationResult();

            var baseline = _registry.GetContract(route);
            var consumers = _registry.GetConsumersForEndpoint(route);

            // 1. Parse candidate draft code in RAM (Zero-Code-Retention)
            var candidateProps = _astParser.ExtractProperties(candidateCode, out string className);

            var impactedConsumersTotal = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // 2. Detect Removed or Renamed Properties (In baseline, but missing in candidate)
            foreach (var baseProp in baseline.Properties.Values)
            {
                if (!candidateProps.ContainsKey(baseProp.Name))
                {
                    // Find which consumers depend on this missing field
                    var affected = consumers
                        .Where(c => c.RequiredFields.Contains(baseProp.Name, StringComparer.OrdinalIgnoreCase))
                        .Select(c => c.ConsumerServiceName)
                        .ToList();

                    foreach (var a in affected) impactedConsumersTotal.Add(a);

                    var alert = DiagnosticMessageFactory.CreateAlert(
                        ViolationType.FieldRemoved,
                        baseProp.Name,
                        baseProp.Type,
                        "none",
                        baseProp.LineNumber,
                        className,
                        affected
                    );

                    result.Violations.Add(alert);
                }
            }

            // 3. Detect Type Mutations & Strictness Changes
            foreach (var candProp in candidateProps.Values)
            {
                if (baseline.Properties.TryGetValue(candProp.Name, out var baseProp))
                {
                    // Check for primitive type mutation (e.g. decimal -> string)
                    if (!candProp.Type.Equals(baseProp.Type, StringComparison.OrdinalIgnoreCase))
                    {
                        var affected = consumers
                            .Where(c => c.RequiredFields.Contains(candProp.Name, StringComparer.OrdinalIgnoreCase))
                            .Select(c => c.ConsumerServiceName)
                            .ToList();

                        foreach (var a in affected) impactedConsumersTotal.Add(a);

                        var alert = DiagnosticMessageFactory.CreateAlert(
                            ViolationType.TypeMutation,
                            candProp.Name,
                            baseProp.Type,
                            candProp.Type,
                            candProp.LineNumber,
                            className,
                            affected
                        );

                        result.Violations.Add(alert);
                    }
                    // Check for Nullability Strictening
                    else if (baseProp.IsNullable && !candProp.IsNullable)
                    {
                        var affected = consumers
                            .Where(c => c.RequiredFields.Contains(candProp.Name, StringComparer.OrdinalIgnoreCase))
                            .Select(c => c.ConsumerServiceName)
                            .ToList();

                        foreach (var a in affected) impactedConsumersTotal.Add(a);

                        var alert = DiagnosticMessageFactory.CreateAlert(
                            ViolationType.NullabilityStrictened,
                            candProp.Name,
                            baseProp.Type,
                            candProp.Type,
                            candProp.LineNumber,
                            className,
                            affected
                        );

                        result.Violations.Add(alert);
                    }
                }
            }

            stopwatch.Stop();

            result.HasViolation = result.Violations.Count > 0;
            result.ImpactedServices = impactedConsumersTotal.ToList();
            result.IsSynchronized = !result.HasViolation;
            result.ExecutionTimeMs = stopwatch.ElapsedMilliseconds;

            if (result.HasViolation)
            {
                result.Message = $"🚨 Architectural Invariant Breached! {result.Violations.Count} violation(s) detected affecting {result.ImpactedServices.Count} consumer service(s).";
            }
            else
            {
                result.Message = "✅ Contract Invariant Satisfied: Candidate code is 100% harmonious with registered consumers.";
            }

            return result;
        }

        public ProjectAuditReport RunFullAudit()
        {
            var report = new ProjectAuditReport();
            var allContracts = _registry.GetAllContracts();

            report.ScannedEndpointsCount = allContracts.Count;

            foreach (var contract in allContracts)
            {
                var summary = new EndpointAuditSummary
                {
                    Route = contract.Route,
                    ServiceName = contract.ServiceName,
                    DtoName = contract.DtoName,
                    Version = contract.Version
                };

                // Validate the contract against its active raw code
                var validation = ValidateCandidate(contract.Route, contract.RawCode);
                var consumers = _registry.GetConsumersForEndpoint(contract.Route);
                summary.ImpactedConsumers = consumers.Select(c => c.ConsumerServiceName).ToList();

                if (validation.HasViolation)
                {
                    summary.Status = "BROKEN";
                    summary.Violations = validation.Violations.Select(v => v.Title).ToList();
                    report.BrokenCount++;
                }
                else
                {
                    summary.Status = "IN_SYNC";
                    report.InSyncCount++;
                }

                report.Endpoints.Add(summary);
            }

            // Calculate score: (InSync / Total) * 100
            report.IntegrityScore = report.ScannedEndpointsCount > 0
                ? (int)Math.Round((double)report.InSyncCount / report.ScannedEndpointsCount * 100)
                : 100;

            return report;
        }
    }
}
