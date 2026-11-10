using System;
using System.Linq;
using CodeScout.Core.Git;
using CodeScout.Core.Models;
using CodeScout.Core.Roslyn;
using CodeScout.Core.Storage;
using Microsoft.AspNetCore.Mvc;

namespace CodeScoutWeb.Controllers
{
    [ApiController]
    [Route("api/codescout")]
    public class CodeScoutApiController : ControllerBase
    {
        private readonly IBaselineStorageService _storage;
        private readonly IRoslynContractExtractor _roslyn;
        private readonly IInvariantRuleEngine _ruleEngine;
        private readonly IGitIntegrationService _git;

        public CodeScoutApiController(
            IBaselineStorageService storage,
            IRoslynContractExtractor roslyn,
            IInvariantRuleEngine ruleEngine,
            IGitIntegrationService git)
        {
            _storage = storage;
            _roslyn = roslyn;
            _ruleEngine = ruleEngine;
            _git = git;
        }

        // 1. Live real-time inspection endpoint (called per keystroke from VS Code or Monaco Studio)
        [HttpPost("validate-draft")]
        public IActionResult ValidateDraft([FromBody] ValidationRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.CodeText))
            {
                return BadRequest(new { message = "Code buffer cannot be empty." });
            }

            var store = _storage.GetCurrentStore();
            var baseline = _storage.GetContract(request.Route);

            // In-Memory Roslyn AST Extraction (<3ms)
            var candidate = _roslyn.ExtractFromSourceText(request.CodeText, request.Route);

            // If baseline has no properties or does not match candidate DTO, return clean
            if (baseline == null || baseline.Properties == null || baseline.Properties.Count == 0 ||
                (!string.IsNullOrEmpty(baseline.DtoName) && !string.IsNullOrEmpty(candidate.DtoName) &&
                 !baseline.DtoName.Equals(candidate.DtoName, StringComparison.OrdinalIgnoreCase)))
            {
                return Ok(new ValidationResult
                {
                    ActiveRoute = request.Route,
                    HasViolation = false,
                    Violations = new List<InvariantViolation>(),
                    ImpactedServices = new List<string>()
                });
            }

            // Invariant evaluation across CS-ERR-001 through CS-ERR-007
            var result = _ruleEngine.EvaluateContractDelta(baseline, candidate, store.ConsumerTopology);

            // Check if remote tracking branch has contract drift
            var gitStatus = _git.CheckRemoteDriftStatus();
            if (gitStatus.HasRemoteDrift)
            {
                result.GitDriftWarning = gitStatus.DriftNotice;
            }

            return Ok(result);
        }

        // 2. Safe Git Remote Drift Radar (checks origin/main without destructive git pull)
        [HttpGet("git-status")]
        public IActionResult GetGitStatus()
        {
            var status = _git.CheckRemoteDriftStatus();
            return Ok(status);
        }

        // 3. Semantic Git Diff Engine (character delta vs contract delta)
        [HttpGet("git-diff")]
        public IActionResult GetSemanticGitDiff()
        {
            var diff = _git.ComputeSemanticGitDiff();
            return Ok(diff);
        }

        // 4. Pre-Commit Verification Hook (simulates .git/hooks/pre-commit execution)
        [HttpPost("verify-staged")]
        public IActionResult VerifyStagedChanges()
        {
            var result = _git.VerifyStagedChanges();
            return Ok(result);
        }

        // 5. Approve and promote candidate contract into .codescout/contracts.json
        [HttpPost("approve-contract")]
        public IActionResult ApproveContract([FromBody] ApproveContractRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.NewCodeText))
            {
                return BadRequest(new { message = "Approved code buffer cannot be empty." });
            }

            var candidate = _roslyn.ExtractFromSourceText(request.NewCodeText, request.Route);
            var current = _storage.GetContract(request.Route);

            string nextVersion = "v2.0";
            if (current != null && current.Version.StartsWith("v"))
            {
                if (double.TryParse(current.Version.TrimStart('v'), out double vNum))
                {
                    nextVersion = $"v{vNum + 0.1:0.0}";
                }
            }

            _storage.PromoteContract(request.Route, nextVersion, candidate);

            return Ok(new
            {
                success = true,
                message = $"🚀 Contract promoted successfully to version {nextVersion} by {request.ApprovedBy}!",
                newVersion = nextVersion,
                endpoint = request.Route
            });
        }

        // 6. System-wide Audit Report
        [HttpGet("audit")]
        public IActionResult GetAuditReport()
        {
            var store = _storage.GetCurrentStore();
            var total = store.Endpoints.Count;
            var broken = store.Endpoints.Values.Count(e => e.Status != "IN_SYNC");
            var score = total > 0 ? (int)Math.Round(((double)(total - broken) / total) * 100) : 100;

            return Ok(new
            {
                projectName = store.ProjectName,
                integrityScore = score,
                scannedEndpointsCount = total,
                brokenCount = broken,
                endpoints = store.Endpoints.Values.ToList()
            });
        }

        // 7. Reset endpoint
        [HttpPost("reset")]
        public IActionResult ResetDemo()
        {
            var store = _storage.GetCurrentStore();
            store.Endpoints["/api/orders/checkout"] = new EndpointContract
            {
                Route = "/api/orders/checkout",
                ServiceName = "OrderService",
                ControllerName = "OrderController",
                ActionName = "Checkout",
                DtoName = "OrderDto",
                ReturnType = "IActionResult",
                Version = "v1.0",
                RawCode = "public class OrderDto\n{\n    public int OrderId { get; set; }\n    public decimal Amount { get; set; }\n    public string UserId { get; set; }\n    public string Status { get; set; }\n}",
                Properties = new Dictionary<string, PropertyDef>(StringComparer.OrdinalIgnoreCase)
                {
                    ["OrderId"] = new PropertyDef { Name = "OrderId", Type = "int", LineNumber = 3 },
                    ["Amount"] = new PropertyDef { Name = "Amount", Type = "decimal", LineNumber = 4 },
                    ["UserId"] = new PropertyDef { Name = "UserId", Type = "string", LineNumber = 5 },
                    ["Status"] = new PropertyDef { Name = "Status", Type = "string", LineNumber = 6 }
                },
                ImpactedConsumers = new List<string> { "BillingService", "MobileApp (iOS / Android)", "NotificationWorker" },
                Status = "IN_SYNC"
            };

            store.ConsumerTopology = new List<ConsumerDependency>
            {
                new ConsumerDependency
                {
                    ConsumerServiceName = "BillingService",
                    ConsumerType = "Microservice",
                    ProducerEndpointRoute = "/api/orders/checkout",
                    RequiredFields = new List<string> { "OrderId", "Amount" },
                    FailureMode = "Fatal Crash: Throws NullReferenceException when calculating payment gateway credit card charges."
                },
                new ConsumerDependency
                {
                    ConsumerServiceName = "MobileApp (iOS / Android)",
                    ConsumerType = "MobileApp",
                    ProducerEndpointRoute = "/api/orders/checkout",
                    RequiredFields = new List<string> { "OrderId", "Amount", "Status" },
                    FailureMode = "Deserialization Failure: Client JSON deserialization parser crashes on missing or mutated primitive types upon receipt."
                },
                new ConsumerDependency
                {
                    ConsumerServiceName = "NotificationWorker",
                    ConsumerType = "Worker",
                    ProducerEndpointRoute = "/api/orders/checkout",
                    RequiredFields = new List<string> { "OrderId", "UserId" },
                    FailureMode = "Delivery Failure: Cannot resolve customer recipient profile to dispatch SMS / Email receipt."
                }
            };

            _storage.SaveStore(store);
            return Ok(new { success = true, message = "Contracts baseline reset to canonical approved state." });
        }
    }

    public class ValidationRequest
    {
        public string Route { get; set; } = "/api/orders/checkout";
        public string CodeText { get; set; } = string.Empty;
    }

    public class ApproveContractRequest
    {
        public string Route { get; set; } = "/api/orders/checkout";
        public string NewCodeText { get; set; } = string.Empty;
        public string ApprovedBy { get; set; } = "Developer";
    }
}
