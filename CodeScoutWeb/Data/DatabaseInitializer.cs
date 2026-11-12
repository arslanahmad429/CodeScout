using Dapper;

namespace CodeScoutWeb.Data;

public class DatabaseInitializer
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(IDbConnectionFactory connectionFactory, ILogger<DatabaseInitializer> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task InitializeAsync()
    {
        using var connection = _connectionFactory.CreateConnection();

        // 1. Create Users Table via Dapper
        const string createUsersTableSql = @"
            CREATE TABLE IF NOT EXISTS Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                FullName TEXT NOT NULL,
                Email TEXT NOT NULL UNIQUE,
                PasswordHash TEXT NOT NULL,
                Role TEXT NOT NULL,
                CreatedAt TEXT NOT NULL
            );";
        await connection.ExecuteAsync(createUsersTableSql);

        // 2. Create MonitoredServices Table via Dapper (CRUD Entity)
        const string createServicesTableSql = @"
            CREATE TABLE IF NOT EXISTS MonitoredServices (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId INTEGER NOT NULL,
                ServiceName TEXT NOT NULL,
                BaseRoute TEXT NOT NULL,
                TechStack TEXT NOT NULL,
                Status TEXT NOT NULL,
                Description TEXT,
                UpdatedAt TEXT NOT NULL
            );";
        await connection.ExecuteAsync(createServicesTableSql);

        // 3. Seed Default User if table is empty
        var userCount = await connection.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM Users;");
        if (userCount == 0)
        {
            // Simple hashed password for demo (BCrypt/SHA256 representation)
            const string seedUserSql = @"
                INSERT INTO Users (FullName, Email, PasswordHash, Role, CreatedAt)
                VALUES (@FullName, @Email, @PasswordHash, @Role, @CreatedAt);";

            var defaultUser = new
            {
                FullName = "Arslan Ahmad",
                Email = "arslan@codescout.io",
                PasswordHash = HashPassword("Admin123!"),
                Role = "Lead Architect",
                CreatedAt = DateTime.UtcNow.ToString("o")
            };
            await connection.ExecuteAsync(seedUserSql, defaultUser);
            _logger.LogInformation("[Dapper Init] Seeded initial developer account: arslan@codescout.io");
        }

        // 4. Seed Initial Monitored Microservices if table is empty
        var serviceCount = await connection.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM MonitoredServices;");
        if (serviceCount == 0)
        {
            const string seedServicesSql = @"
                INSERT INTO MonitoredServices (UserId, ServiceName, BaseRoute, TechStack, Status, Description, UpdatedAt)
                VALUES (@UserId, @ServiceName, @BaseRoute, @TechStack, @Status, @Description, @UpdatedAt);";

            var defaultServices = new[]
            {
                new { UserId = 1, ServiceName = "BillingGateway", BaseRoute = "/api/v1/billing", TechStack = ".NET 10 WebAPI", Status = "Healthy", Description = "Handles PCI-compliant checkout sessions and tokenized card authorizations.", UpdatedAt = DateTime.UtcNow.AddHours(-2).ToString("o") },
                new { UserId = 1, ServiceName = "OrderCheckoutService", BaseRoute = "/api/orders/checkout", TechStack = ".NET 10 Microservice", Status = "Drifting", Description = "Core order placement workflow monitored by Roslyn Invariant Engine for CS-ERR-006 drift.", UpdatedAt = DateTime.UtcNow.AddMinutes(-25).ToString("o") },
                new { UserId = 1, ServiceName = "InventorySyncHub", BaseRoute = "/api/inventory/sync", TechStack = "ASP.NET Core / gRPC", Status = "Healthy", Description = "Real-time stock reservation and warehouse distribution streaming pipeline.", UpdatedAt = DateTime.UtcNow.AddDays(-1).ToString("o") }
            };

            foreach (var svc in defaultServices)
            {
                await connection.ExecuteAsync(seedServicesSql, svc);
            }
            _logger.LogInformation("[Dapper Init] Seeded 3 baseline microservice entities via Dapper.");
        }
    }

    public static string HashPassword(string password)
    {
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var bytes = System.Text.Encoding.UTF8.GetBytes(password + "CodeScoutSalt_2026");
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToBase64String(hash);
    }

    public static bool VerifyPassword(string password, string storedHash)
    {
        return HashPassword(password) == storedHash;
    }
}
