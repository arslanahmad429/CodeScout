using CodeScout.Core.Git;
using CodeScout.Core.Roslyn;
using CodeScout.Core.Storage;

var builder = WebApplication.CreateBuilder(args);

// Add MVC & Razor services
builder.Services.AddControllersWithViews();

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
app.UseAuthorization();

app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
