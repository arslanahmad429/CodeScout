using CodeScoutWeb.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Register CodeScout Engine Services
builder.Services.AddSingleton<IAstParserService, AstParserService>();
builder.Services.AddSingleton<IContractRegistryService, ContractRegistryService>();
builder.Services.AddSingleton<IContractDiffEngine, ContractDiffEngine>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllers(); // For API endpoints (/api/codescout/...)
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
