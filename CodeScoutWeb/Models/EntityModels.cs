using System.ComponentModel.DataAnnotations;

namespace CodeScoutWeb.Models;

public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "Developer";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class MonitoredService
{
    public int Id { get; set; }
    public int UserId { get; set; }
    
    [Required(ErrorMessage = "Service name is required")]
    [Display(Name = "Service Name")]
    public string ServiceName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Base API route is required")]
    [Display(Name = "Base Route")]
    public string BaseRoute { get; set; } = string.Empty;

    [Display(Name = "Tech Stack")]
    public string TechStack { get; set; } = ".NET 10";

    public string Status { get; set; } = "Healthy"; // Healthy, Drifting, Review Required

    public string? Description { get; set; }

    [Display(Name = "Last Audit / Update")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class LoginViewModel
{
    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email address")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Remember Me")]
    public bool RememberMe { get; set; } = true;
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Full Name is required")]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email address")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Role / Title is required")]
    public string Role { get; set; } = "Software Engineer";

    [Required(ErrorMessage = "Password is required")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "Confirm Password")]
    [Compare("Password", ErrorMessage = "Passwords do not match")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class DashboardViewModel
{
    public User CurrentUser { get; set; } = new();
    public List<MonitoredService> Services { get; set; } = new();
    public int TotalServices => Services.Count;
    public int HealthyCount => Services.Count(s => s.Status == "Healthy");
    public int DriftingCount => Services.Count(s => s.Status == "Drifting");
    public int ReviewCount => Services.Count(s => s.Status == "Review Required");
}
