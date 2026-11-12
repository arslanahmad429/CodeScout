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
    private readonly ILogger<DashboardController> _logger;

    public DashboardController(
        IServiceRepository serviceRepository,
        IUserRepository userRepository,
        ILogger<DashboardController> logger)
    {
        _serviceRepository = serviceRepository;
        _userRepository = userRepository;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = GetCurrentUserId();
        var user = await _userRepository.GetByIdAsync(userId) ?? new User
        {
            FullName = User.Identity?.Name ?? "Developer",
            Email = User.FindFirstValue(ClaimTypes.Email) ?? "dev@codescout.io",
            Role = User.FindFirstValue(ClaimTypes.Role) ?? "Architect"
        };

        // Fetch all monitored services via Dapper Micro-ORM
        var services = (await _serviceRepository.GetAllAsync()).ToList();

        var viewModel = new DashboardViewModel
        {
            CurrentUser = user,
            Services = services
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

        // Dapper INSERT execution
        var newId = await _serviceRepository.CreateAsync(service);
        _logger.LogInformation("Created new MonitoredService {Name} with Id {Id} via Dapper.", service.ServiceName, newId);

        TempData["SuccessMessage"] = $"Service '{service.ServiceName}' successfully registered and monitored by Sentinel.";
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

        // Dapper UPDATE execution
        var success = await _serviceRepository.UpdateAsync(service);
        if (success)
        {
            _logger.LogInformation("Updated MonitoredService {Id} via Dapper.", service.Id);
            TempData["SuccessMessage"] = $"Service '{service.ServiceName}' updated successfully via Dapper.";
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

        // Dapper DELETE execution
        var success = await _serviceRepository.DeleteAsync(id);
        if (success)
        {
            _logger.LogInformation("Deleted MonitoredService {Id} via Dapper.", id);
            TempData["SuccessMessage"] = $"Service '{name}' removed from telemetry monitoring.";
        }
        else
        {
            TempData["ErrorMessage"] = "Failed to remove service.";
        }

        return RedirectToAction(nameof(Index));
    }

    private int GetCurrentUserId()
    {
        var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(idClaim, out var id) ? id : 1;
    }
}
