using System.ComponentModel.DataAnnotations;

namespace CodeScoutWeb.Models;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class TableNameAttribute : Attribute
{
    public string Name { get; }
    public TableNameAttribute(string name) => Name = name;
}

[AttributeUsage(AttributeTargets.Property, Inherited = false)]
public sealed class PrimaryKeyAttribute : Attribute
{
}

/// <summary>
/// Customized Identity User Entity tailored to CodeScout API Contract Sentinel requirements.
/// Includes developer organization, GitHub handle for pre-commit hooks, primary stack, and alert channels.
/// </summary>
[TableName("Users")]
public class User
{
    [PrimaryKey]
    public int Id { get; set; }

    [Required]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public string Role { get; set; } = "Software Engineer";

    // Customized Sign-Up Fields for CodeScout Domain
    public string OrganizationName { get; set; } = "PUCIT Enterprise Lab";
    public string GitHubUsername { get; set; } = "developer";
    public string PrimaryTechStack { get; set; } = ".NET 10 / C#";
    public string NotificationChannel { get; set; } = "IDE + Pre-Commit Hook";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Repository Entity #2: Monitored Microservice Baseline
/// </summary>
[TableName("MonitoredServices")]
public class MonitoredService
{
    [PrimaryKey]
    public int Id { get; set; }

    public int UserId { get; set; }
    
    [Required(ErrorMessage = "Service name is required")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Service name must be 2 to 80 characters")]
    [Display(Name = "Service Name")]
    public string ServiceName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Base API route is required")]
    [Display(Name = "Base Route")]
    public string BaseRoute { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tech Stack is required")]
    [Display(Name = "Tech Stack")]
    public string TechStack { get; set; } = ".NET 10 WebAPI";

    [Required]
    [Display(Name = "Contract Health Status")]
    public string Status { get; set; } = "Healthy"; // Healthy, Drifting, Review Required

    [Display(Name = "Service Purpose / Invariant Scope")]
    public string? Description { get; set; }

    [Display(Name = "Last Audit / Update")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Repository Entity #3: Roslyn AST Invariant Rule Configuration
/// </summary>
[TableName("ContractRules")]
public class ContractRule
{
    [PrimaryKey]
    public int Id { get; set; }

    [Required(ErrorMessage = "Rule code is required")]
    [Display(Name = "Rule Code")]
    public string RuleCode { get; set; } = "CS-ERR-001";

    [Required(ErrorMessage = "Rule title is required")]
    [Display(Name = "Rule Title")]
    public string Title { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Category")]
    public string Category { get; set; } = "AST Contract";

    [Required]
    [Display(Name = "Severity")]
    public string Severity { get; set; } = "Critical"; // Critical, Breaking, Warning

    [Display(Name = "Enabled")]
    public bool IsEnabled { get; set; } = true;

    [Display(Name = "Rule Specification")]
    public string Description { get; set; } = string.Empty;
}

/// <summary>
/// Repository Entity #4: Downstream Consumer Dependency Graph (Blast Radius Topology)
/// </summary>
[TableName("ConsumerSubscriptions")]
public class ConsumerSubscription
{
    [PrimaryKey]
    public int Id { get; set; }

    [Required(ErrorMessage = "Consumer service name is required")]
    [Display(Name = "Consumer Service")]
    public string ConsumerServiceName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Producer endpoint route is required")]
    [Display(Name = "Subscribed Producer Route")]
    public string ProducerRoute { get; set; } = "/api/v1/billing";

    [Required(ErrorMessage = "Required contract fields are mandatory")]
    [Display(Name = "Required DTO Fields (CSV)")]
    public string RequiredFields { get; set; } = "OrderId, TotalAmount";

    [Display(Name = "Owner Engineering Team")]
    public string OwnerTeam { get; set; } = "Checkout & Payments";

    [EmailAddress]
    [Display(Name = "Alert Contact Email")]
    public string ContactEmail { get; set; } = "alerts@codescout.io";

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Repository Entity #5: Pre-Commit & Live AST Audit Incident Log
/// </summary>
[TableName("AuditIncidents")]
public class AuditIncident
{
    [PrimaryKey]
    public int Id { get; set; }

    [Required]
    [Display(Name = "Target Service")]
    public string ServiceName { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Breached Rule")]
    public string RuleCode { get; set; } = "CS-ERR-006";

    [Required]
    [Display(Name = "Mutated / Deleted Field")]
    public string ViolatedField { get; set; } = string.Empty;

    [Required]
    public string Severity { get; set; } = "Critical";

    [Display(Name = "Intercept Source")]
    public string DetectedBy { get; set; } = "Roslyn AST Pre-Commit Guard";

    [Display(Name = "Resolution Status")]
    public string ResolutionStatus { get; set; } = "Blocked Commit"; // Blocked Commit, Auto-Healed, Promoted

    public DateTime DetectedAt { get; set; } = DateTime.UtcNow;
}

public class LoginViewModel
{
    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email address")]
    [Display(Name = "Developer Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Remember Session")]
    public bool RememberMe { get; set; } = true;
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Full Name is required")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 80 characters")]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email address")]
    [Display(Name = "Work / University Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Role / Title is required")]
    [Display(Name = "Engineering Role")]
    public string Role { get; set; } = "Software Engineer";

    // Customized Project-Specific Sign-Up Fields (Submission 3 Requirement #1)
    [Required(ErrorMessage = "Organization or Team Name is required")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Organization name must be 2 to 100 characters")]
    [Display(Name = "Organization / Microservice Team")]
    public string OrganizationName { get; set; } = string.Empty;

    [Required(ErrorMessage = "GitHub handle is required for pre-commit hook binding")]
    [StringLength(50, MinimumLength = 2)]
    [Display(Name = "GitHub Username")]
    public string GitHubUsername { get; set; } = string.Empty;

    [Required(ErrorMessage = "Primary Tech Stack is required")]
    [Display(Name = "Primary Service Tech Stack")]
    public string PrimaryTechStack { get; set; } = ".NET 10 / C# (Roslyn AST)";

    [Required]
    [Display(Name = "Drift Alert Channel")]
    public string NotificationChannel { get; set; } = "VS Code IDE + Git Pre-Commit Hook";

    [Required(ErrorMessage = "Password is required")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters")]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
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
    public List<ContractRule> ContractRules { get; set; } = new();
    public List<ConsumerSubscription> ConsumerSubscriptions { get; set; } = new();
    public List<AuditIncident> AuditIncidents { get; set; } = new();

    public int TotalServices => Services.Count;
    public int HealthyCount => Services.Count(s => s.Status == "Healthy");
    public int DriftingCount => Services.Count(s => s.Status == "Drifting");
    public int ReviewCount => Services.Count(s => s.Status == "Review Required");
    public int ActiveRulesCount => ContractRules.Count(r => r.IsEnabled);
    public int TotalConsumersCount => ConsumerSubscriptions.Count;
    public int TotalIncidentsCount => AuditIncidents.Count;
}
