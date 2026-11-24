using Microsoft.AspNetCore.Authentication.Cookies;
using CodeScout.Core.Git;
using CodeScout.Core.Roslyn;
using CodeScout.Core.Storage;
using CodeScoutWeb.Data;

var builder = WebApplication.CreateBuilder(args);

// Add MVC & Razor services
builder.Services.AddControllersWithViews();

// Register Dapper Data Persistence Layer & Generic Repository Pattern (Submission 3 Requirement #2)
builder.Services.AddSingleton<IDbConnectionFactory, SqliteConnectionFactory>();
builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IServiceRepository, ServiceRepository>();
builder.Services.AddScoped<IContractRuleRepository, ContractRuleRepository>();
builder.Services.AddScoped<IConsumerSubscriptionRepository, ConsumerSubscriptionRepository>();
builder.Services.AddScoped<IAuditIncidentRepository, AuditIncidentRepository>();
builder.Services.AddSingleton<DatabaseInitializer>();

// Cookie Authentication & Customized Identity Claims (Submission 3 Requirement #1)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

// Resolve repository root directory (parent of CodeScoutWeb if running locally)
var workspaceRoot = Directory.GetParent(builder.Environment.ContentRootPath)?.FullName ?? builder.Environment.ContentRootPath;

// Register CodeScout Core Engine Services
builder.Services.AddSingleton<IRoslynContractExtractor, RoslynContractExtractor>();
builder.Services.AddSingleton<IInvariantRuleEngine, InvariantRuleEngine>();
builder.Services.AddSingleton<IBaselineStorageService>(sp => new BaselineStorageService(workspaceRoot));
builder.Services.AddSingleton<IGitIntegrationService>(sp =>
{
    var storage = sp.GetRequiredService<IBaselineStorageService>();
    var roslyn = sp.GetRequiredService<IRoslynContractExtractor>();
    var ruleEngine = sp.GetRequiredService<IInvariantRuleEngine>();
    return new GitIntegrationService(storage, roslyn, ruleEngine, workspaceRoot);
});

var app = builder.Build();

// Automatically initialize SQLite database and Dapper tables on startup
using (var scope = app.Services.CreateScope())
{
    var dbInit = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
    await dbInit.InitializeAsync();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

var contentTypeProvider = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider();
contentTypeProvider.Mappings[".vsix"] = "application/octet-stream";
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = contentTypeProvider
});

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
