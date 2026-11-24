using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using CodeScoutWeb.Data;
using CodeScoutWeb.Models;

namespace CodeScoutWeb.Controllers;

public class AccountController : Controller
{
    private readonly IUserRepository _userRepository;
    private readonly ILogger<AccountController> _logger;

    public AccountController(IUserRepository userRepository, ILogger<AccountController> logger)
    {
        _userRepository = userRepository;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Dashboard");
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userRepository.GetByEmailAsync(model.Email);
        if (user == null || !DatabaseInitializer.VerifyPassword(model.Password, user.PasswordHash))
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password. (Demo account: arslan@codescout.io / Admin123!)");
            return View(model);
        }

        await SignInUserWithCustomClaimsAsync(user, model.RememberMe);
        _logger.LogInformation("User {Email} logged in with customized Identity claims.", user.Email);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Dashboard");
    }

    [HttpGet]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Dashboard");
        }

        return View(new RegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var existing = await _userRepository.GetByEmailAsync(model.Email);
        if (existing != null)
        {
            ModelState.AddModelError("Email", "An account with this email address already exists.");
            return View(model);
        }

        var user = new User
        {
            FullName = model.FullName.Trim(),
            Email = model.Email.Trim().ToLowerInvariant(),
            Role = string.IsNullOrWhiteSpace(model.Role) ? "Software Engineer" : model.Role.Trim(),
            OrganizationName = model.OrganizationName.Trim(),
            GitHubUsername = model.GitHubUsername.Trim().TrimStart('@'),
            PrimaryTechStack = model.PrimaryTechStack.Trim(),
            NotificationChannel = model.NotificationChannel.Trim(),
            PasswordHash = DatabaseInitializer.HashPassword(model.Password),
            CreatedAt = DateTime.UtcNow
        };

        var newUserId = await _userRepository.CreateAsync(user);
        user.Id = newUserId;

        await SignInUserWithCustomClaimsAsync(user, isPersistent: true);

        _logger.LogInformation("New developer {Email} registered with customized Identity profile (Org: {Org}, GitHub: {GitHub}).",
            user.Email, user.OrganizationName, user.GitHubUsername);
        TempData["SuccessMessage"] = $"Welcome to CodeScout Sentinel, {user.FullName} (@{user.GitHubUsername} • {user.OrganizationName})!";
        return RedirectToAction("Index", "Dashboard");
    }

    /// <summary>
    /// AJAX Endpoint: Real-time Email Availability Check for Customized Sign-Up Form (Submission 3 Requirement #3)
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> CheckEmailAjax(string? email)
    {
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            return Json(new { valid = false, available = false, message = "Enter a valid work or university email address." });
        }

        bool exists = await _userRepository.EmailExistsAsync(email);
        return Json(new
        {
            valid = true,
            available = !exists,
            message = exists
                ? "This email is already registered in CodeScout Identity."
                : "Email is available for developer onboarding."
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        _logger.LogInformation("User signed out.");
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    private async Task SignInUserWithCustomClaimsAsync(User user, bool isPersistent)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role),
            // Customized Domain Identity Claims (Submission 3 Requirement #1)
            new Claim("OrganizationName", user.OrganizationName),
            new Claim("GitHubUsername", user.GitHubUsername),
            new Claim("PrimaryTechStack", user.PrimaryTechStack),
            new Claim("NotificationChannel", user.NotificationChannel)
        };

        var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var authProperties = new AuthenticationProperties
        {
            IsPersistent = isPersistent,
            ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
        };

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(claimsIdentity),
            authProperties);
    }
}
