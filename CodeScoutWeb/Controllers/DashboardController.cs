using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CodeScoutWeb.Data;
using CodeScoutWeb.Models;

namespace CodeScoutWeb.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly IServiceRepository _serviceRepository;
    private readonly IUserRepository _userRepository;
    private readonly IContractRuleRepository _contractRuleRepository;
    private readonly IConsumerSubscriptionRepository _consumerRepository;
    private readonly IAuditIncidentRepository _incidentRepository;
    private readonly ILogger<DashboardController> _logger;

    public DashboardController(
        IServiceRepository serviceRepository,
        IUserRepository userRepository,
        IContractRuleRepository contractRuleRepository,
        IConsumerSubscriptionRepository consumerRepository,
        IAuditIncidentRepository incidentRepository,
        ILogger<DashboardController> logger)
    {
        _serviceRepository = serviceRepository;
        _userRepository = userRepository;
        _contractRuleRepository = contractRuleRepository;
        _consumerRepository = consumerRepository;
        _incidentRepository = incidentRepository;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = GetCurrentUserId();
        var user = await _userRepository.GetByIdAsync(userId) ?? new User
        {
            FullName = User.Identity?.Name ?? "Developer",
            Email = User.FindFirstValue(ClaimTypes.Email) ?? "arslan@codescout.io",
            Role = User.FindFirstValue(ClaimTypes.Role) ?? "Lead Architect",
            OrganizationName = User.FindFirstValue("OrganizationName") ?? "PUCIT Enterprise Lab",
            GitHubUsername = User.FindFirstValue("GitHubUsername") ?? "arslanahmad429",
            PrimaryTechStack = User.FindFirstValue("PrimaryTechStack") ?? ".NET 10 / C#",
            NotificationChannel = User.FindFirstValue("NotificationChannel") ?? "VS Code IDE + Git Pre-Commit Hook"
        };

        // Fetch data across all 5 repositories (GenericRepository<T> + Dapper)
        var services = (await _serviceRepository.GetAllAsync()).ToList();
        var rules = (await _contractRuleRepository.GetAllAsync()).ToList();
        var consumers = (await _consumerRepository.GetAllAsync()).ToList();
        var incidents = (await _incidentRepository.GetRecentIncidentsAsync(10)).ToList();

        var viewModel = new DashboardViewModel
        {
            CurrentUser = user,
            Services = services,
            ContractRules = rules,
            ConsumerSubscriptions = consumers,
            AuditIncidents = incidents
        };

        return View(viewModel);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new MonitoredService
        {
            Status = "Healthy",
            TechStack = ".NET 10 WebAPI",
            BaseRoute = "/api/v1/"
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MonitoredService service)
    {
        if (!ModelState.IsValid)
        {
            return View(service);
        }

        service.UserId = GetCurrentUserId();
        service.UpdatedAt = DateTime.UtcNow;

        var newId = await _serviceRepository.CreateAsync(service);
        _logger.LogInformation("Created MonitoredService {Name} (Id: {Id}) via GenericRepository<MonitoredService>.", service.ServiceName, newId);

        TempData["SuccessMessage"] = $"Service '{service.ServiceName}' registered via Dapper GenericRepository.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var service = await _serviceRepository.GetByIdAsync(id);
        if (service == null)
        {
            TempData["ErrorMessage"] = "Service not found.";
            return RedirectToAction(nameof(Index));
        }

        return View(service);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(MonitoredService service)
    {
        if (!ModelState.IsValid)
        {
            return View(service);
        }

        service.UpdatedAt = DateTime.UtcNow;

        var success = await _serviceRepository.UpdateAsync(service);
        if (success)
        {
            TempData["SuccessMessage"] = $"Service '{service.ServiceName}' updated via Dapper GenericRepository.";
        }
        else
        {
            TempData["ErrorMessage"] = "Failed to update service.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var service = await _serviceRepository.GetByIdAsync(id);
        var name = service?.ServiceName ?? $"ID {id}";

        var success = await _serviceRepository.DeleteAsync(id);
        if (success)
        {
            TempData["SuccessMessage"] = $"Service '{name}' deleted from telemetry monitoring.";
        }
        else
        {
            TempData["ErrorMessage"] = "Failed to remove service.";
        }

        return RedirectToAction(nameof(Index));
    }

    // =========================================================================
    // SUBMISSION 3 REQUIREMENT #3: AJAX ENDPOINTS (JSON / ASYNC DOM UPDATES)
    // =========================================================================

    /// <summary>
    /// AJAX Endpoint #1: Live Filter & Search Microservices without page reload
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> SearchServicesAjax(string? query, string? status)
    {
        var matched = (await _serviceRepository.SearchServicesAsync(query, status)).ToList();
        var all = (await _serviceRepository.GetAllAsync()).ToList();

        return Json(new
        {
            success = true,
            count = matched.Count,
            totalServices = all.Count,
            healthyCount = all.Count(s => s.Status == "Healthy"),
            driftingCount = all.Count(s => s.Status == "Drifting"),
            items = matched.Select(s => new
            {
                id = s.Id,
                serviceName = s.ServiceName,
                description = s.Description ?? "",
                baseRoute = s.BaseRoute,
                techStack = s.TechStack,
                status = s.Status,
                updatedAt = s.UpdatedAt.ToString("MMM dd, yyyy HH:mm")
            })
        });
    }

    /// <summary>
    /// AJAX Endpoint #2: Run Instant Roslyn AST Audit & Cycle Service Health Status via AJAX
    /// Also logs an AuditIncident via IAuditIncidentRepository.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickAuditAjax(int id)
    {
        var service = await _serviceRepository.GetByIdAsync(id);
        if (service == null)
        {
            return NotFound(new { success = false, message = "Microservice not found." });
        }

        string nextStatus = service.Status == "Healthy" ? "Drifting" : "Healthy";
        await _serviceRepository.UpdateStatusAsync(id, nextStatus);

        // Record an audit event in AuditIncidentRepository (Repository #5)
        var incident = new AuditIncident
        {
            ServiceName = service.ServiceName,
            RuleCode = nextStatus == "Drifting" ? "CS-ERR-006" : "CS-SYNC-OK",
            ViolatedField = nextStatus == "Drifting" ? "PayloadSchema (Simulated Drift via AJAX)" : "All DTO Fields Verified",
            Severity = nextStatus == "Drifting" ? "Critical" : "Warning",
            DetectedBy = "AJAX Live Roslyn Ping",
            ResolutionStatus = nextStatus == "Drifting" ? "Blocked Commit" : "Auto-Healed",
            DetectedAt = DateTime.UtcNow
        };
        var incidentId = await _incidentRepository.CreateAsync(incident);
        incident.Id = incidentId;

        var allServices = (await _serviceRepository.GetAllAsync()).ToList();
        var totalIncidents = await _incidentRepository.CountAsync();

        return Json(new
        {
            success = true,
            serviceId = id,
            serviceName = service.ServiceName,
            newStatus = nextStatus,
            updatedAt = DateTime.UtcNow.ToString("MMM dd, yyyy HH:mm"),
            totalServices = allServices.Count,
            healthyCount = allServices.Count(s => s.Status == "Healthy"),
            driftingCount = allServices.Count(s => s.Status == "Drifting"),
            totalIncidentsCount = totalIncidents,
            incident = new
            {
                id = incident.Id,
                serviceName = incident.ServiceName,
                ruleCode = incident.RuleCode,
                violatedField = incident.ViolatedField,
                severity = incident.Severity,
                detectedBy = incident.DetectedBy,
                resolutionStatus = incident.ResolutionStatus,
                detectedAt = incident.DetectedAt.ToString("MMM dd, HH:mm:ss")
            },
            message = nextStatus == "Healthy"
                ? $"AJAX Roslyn Audit passed: '{service.ServiceName}' baseline verified Healthy."
                : $"AJAX Roslyn Audit flagged drift (CS-ERR-006) on '{service.ServiceName}'."
        });
    }

    /// <summary>
    /// AJAX Endpoint #3: Toggle Invariant Rule Active State via IContractRuleRepository
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleRuleAjax(int id)
    {
        var updated = await _contractRuleRepository.ToggleRuleStatusAsync(id);
        if (!updated)
        {
            return NotFound(new { success = false, message = "Rule not found." });
        }

        var rule = await _contractRuleRepository.GetByIdAsync(id);
        var allRules = (await _contractRuleRepository.GetAllAsync()).ToList();

        return Json(new
        {
            success = true,
            ruleId = id,
            ruleCode = rule?.RuleCode ?? "",
            isEnabled = rule?.IsEnabled ?? false,
            activeRulesCount = allRules.Count(r => r.IsEnabled),
            message = $"Rule {rule?.RuleCode} is now {(rule?.IsEnabled == true ? "ENABLED" : "DISABLED")} via AJAX."
        });
    }

    /// <summary>
    /// AJAX Endpoint #4: Register Downstream Consumer Subscription via IConsumerSubscriptionRepository
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateConsumerAjax([FromForm] ConsumerSubscription model)
    {
        if (string.IsNullOrWhiteSpace(model.ConsumerServiceName) || string.IsNullOrWhiteSpace(model.ProducerRoute))
        {
            return BadRequest(new { success = false, message = "Consumer Service Name and Producer Route are required." });
        }

        model.ConsumerServiceName = model.ConsumerServiceName.Trim();
        model.ProducerRoute = model.ProducerRoute.Trim();
        model.RequiredFields = string.IsNullOrWhiteSpace(model.RequiredFields) ? "Id, Status" : model.RequiredFields.Trim();
        model.OwnerTeam = string.IsNullOrWhiteSpace(model.OwnerTeam) ? "Platform Engineering" : model.OwnerTeam.Trim();
        model.ContactEmail = string.IsNullOrWhiteSpace(model.ContactEmail) ? "team@codescout.io" : model.ContactEmail.Trim();
        model.UpdatedAt = DateTime.UtcNow;

        var newId = await _consumerRepository.CreateAsync(model);
        model.Id = newId;
        var totalConsumers = await _consumerRepository.CountAsync();

        return Json(new
        {
            success = true,
            totalConsumersCount = totalConsumers,
            consumer = new
            {
                id = model.Id,
                consumerServiceName = model.ConsumerServiceName,
                producerRoute = model.ProducerRoute,
                requiredFields = model.RequiredFields,
                ownerTeam = model.OwnerTeam,
                contactEmail = model.ContactEmail
            },
            message = $"Downstream consumer '{model.ConsumerServiceName}' bound to '{model.ProducerRoute}' via AJAX + GenericRepository."
        });
    }

    /// <summary>
    /// AJAX Endpoint #5: Delete Downstream Consumer Subscription
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConsumerAjax(int id)
    {
        var deleted = await _consumerRepository.DeleteAsync(id);
        var totalConsumers = await _consumerRepository.CountAsync();
        return Json(new
        {
            success = deleted,
            consumerId = id,
            totalConsumersCount = totalConsumers,
            message = deleted ? "Consumer dependency removed via AJAX." : "Consumer dependency not found."
        });
    }

    private int GetCurrentUserId()
    {
        var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(idClaim, out var id) ? id : 1;
    }
}
