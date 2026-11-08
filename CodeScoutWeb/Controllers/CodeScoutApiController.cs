using System.Linq;
using CodeScoutWeb.Models;
using CodeScoutWeb.Services;
using Microsoft.AspNetCore.Mvc;

namespace CodeScoutWeb.Controllers
{
    [ApiController]
    [Route("api/codescout")]
    public class CodeScoutApiController : ControllerBase
    {
        private readonly IContractDiffEngine _diffEngine;
        private readonly IContractRegistryService _registry;
        private readonly IAstParserService _astParser;

        public CodeScoutApiController(
            IContractDiffEngine diffEngine,
            IContractRegistryService registry,
            IAstParserService astParser)
        {
            _diffEngine = diffEngine;
            _registry = registry;
            _astParser = astParser;
        }

        // 1. Live real-time inspection endpoint (called from VS Code or Monaco Playground)
        [HttpPost("validate-draft")]
        public IActionResult ValidateDraft([FromBody] ValidationRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.CodeText))
            {
                return BadRequest(new { message = "Code buffer cannot be empty." });
            }

            var result = _diffEngine.ValidateCandidate(request.Route, request.CodeText);
            return Ok(result);
        }

        // 2. Approve and promote candidate contract to database baseline
        [HttpPost("approve-contract")]
        public IActionResult ApproveContract([FromBody] ApproveContractRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.NewCodeText))
            {
                return BadRequest(new { message = "Approved code buffer cannot be empty." });
            }

            // Extract properties from approved candidate code
            var props = _astParser.ExtractProperties(request.NewCodeText, out string className);
            if (props.Count == 0)
            {
                return BadRequest(new { message = "Could not parse any valid public properties from candidate code." });
            }

            var current = _registry.GetContract(request.Route);
            string nextVersion = "v2.0";
            if (current != null && current.Version.StartsWith("v"))
            {
                if (double.TryParse(current.Version.TrimStart('v'), out double vNum))
                {
                    nextVersion = $"v{vNum + 0.1:0.0}";
                }
            }

            _registry.UpdateContract(request.Route, nextVersion, props, request.NewCodeText);

            return Ok(new
            {
                success = true,
                message = $"🚀 Contract promoted successfully to version {nextVersion} by {request.ApprovedBy}!",
                newVersion = nextVersion,
                endpoint = request.Route
            });
        }

        // 3. System-wide Audit endpoint
        [HttpGet("audit")]
        public IActionResult GetAuditReport()
        {
            var report = _diffEngine.RunFullAudit();
            return Ok(report);
        }

        // 4. Reset endpoint for demo purposes
        [HttpPost("reset")]
        public IActionResult ResetDemo()
        {
            _registry.ResetToDefault();
            return Ok(new { success = true, message = "Demo state reset to default approved baseline." });
        }
    }
}
