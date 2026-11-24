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

        // 1. Create Users Table (Customized Identity Schema)
        const string createUsersTableSql = @"
            CREATE TABLE IF NOT EXISTS Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                FullName TEXT NOT NULL,
                Email TEXT NOT NULL UNIQUE,
                PasswordHash TEXT NOT NULL,
                Role TEXT NOT NULL,
                OrganizationName TEXT NOT NULL DEFAULT 'PUCIT Enterprise Lab',
                GitHubUsername TEXT NOT NULL DEFAULT 'developer',
                PrimaryTechStack TEXT NOT NULL DEFAULT '.NET 10 / C#',
                NotificationChannel TEXT NOT NULL DEFAULT 'IDE + Pre-Commit Hook',
                CreatedAt TEXT NOT NULL
            );";
        await connection.ExecuteAsync(createUsersTableSql);

        // Safe schema migration if existing database lacks custom sign-up columns
        var existingCols = (await connection.QueryAsync<string>("SELECT name FROM pragma_table_info('Users');")).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!existingCols.Contains("OrganizationName"))
            await connection.ExecuteAsync("ALTER TABLE Users ADD COLUMN OrganizationName TEXT NOT NULL DEFAULT 'PUCIT Enterprise Lab';");
        if (!existingCols.Contains("GitHubUsername"))
            await connection.ExecuteAsync("ALTER TABLE Users ADD COLUMN GitHubUsername TEXT NOT NULL DEFAULT 'arslanahmad429';");
        if (!existingCols.Contains("PrimaryTechStack"))
            await connection.ExecuteAsync("ALTER TABLE Users ADD COLUMN PrimaryTechStack TEXT NOT NULL DEFAULT '.NET 10 / C#';");
        if (!existingCols.Contains("NotificationChannel"))
            await connection.ExecuteAsync("ALTER TABLE Users ADD COLUMN NotificationChannel TEXT NOT NULL DEFAULT 'VS Code IDE + Git Pre-Commit Hook';");

        // 2. Create MonitoredServices Table (Repository #2)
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

        // 3. Create ContractRules Table (Repository #3)
        const string createRulesTableSql = @"
            CREATE TABLE IF NOT EXISTS ContractRules (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                RuleCode TEXT NOT NULL UNIQUE,
                Title TEXT NOT NULL,
                Category TEXT NOT NULL,
                Severity TEXT NOT NULL,
                IsEnabled INTEGER NOT NULL DEFAULT 1,
                Description TEXT NOT NULL
            );";
        await connection.ExecuteAsync(createRulesTableSql);

        // 4. Create ConsumerSubscriptions Table (Repository #4)
        const string createConsumersTableSql = @"
            CREATE TABLE IF NOT EXISTS ConsumerSubscriptions (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ConsumerServiceName TEXT NOT NULL,
                ProducerRoute TEXT NOT NULL,
                RequiredFields TEXT NOT NULL,
                OwnerTeam TEXT NOT NULL,
                ContactEmail TEXT NOT NULL,
                UpdatedAt TEXT NOT NULL
            );";
        await connection.ExecuteAsync(createConsumersTableSql);

        // 5. Create AuditIncidents Table (Repository #5)
        const string createIncidentsTableSql = @"
            CREATE TABLE IF NOT EXISTS AuditIncidents (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ServiceName TEXT NOT NULL,
                RuleCode TEXT NOT NULL,
                ViolatedField TEXT NOT NULL,
                Severity TEXT NOT NULL,
                DetectedBy TEXT NOT NULL,
                ResolutionStatus TEXT NOT NULL,
                DetectedAt TEXT NOT NULL
            );";
        await connection.ExecuteAsync(createIncidentsTableSql);

        // Seed Default User
        var userCount = await connection.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM Users;");
        if (userCount == 0)
        {
            const string seedUserSql = @"
                INSERT INTO Users (FullName, Email, PasswordHash, Role, OrganizationName, GitHubUsername, PrimaryTechStack, NotificationChannel, CreatedAt)
                VALUES (@FullName, @Email, @PasswordHash, @Role, @OrganizationName, @GitHubUsername, @PrimaryTechStack, @NotificationChannel, @CreatedAt);";

            await connection.ExecuteAsync(seedUserSql, new
            {
                FullName = "Arslan Ahmad",
                Email = "arslan@codescout.io",
                PasswordHash = HashPassword("Admin123!"),
                Role = "Lead Architect",
                OrganizationName = "PUCIT Distributed Systems Lab",
                GitHubUsername = "arslanahmad429",
                PrimaryTechStack = ".NET 10 / C# (Roslyn AST)",
                NotificationChannel = "VS Code IDE + Git Pre-Commit Hook",
                CreatedAt = DateTime.UtcNow.ToString("o")
            });
            _logger.LogInformation("[Dapper Init] Seeded initial developer account: arslan@codescout.io");
        }

        // Seed Monitored Microservices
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
        }

        // Seed ContractRules (Repository #3)
        var ruleCount = await connection.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM ContractRules;");
        if (ruleCount == 0)
        {
            const string seedRulesSql = @"
                INSERT INTO ContractRules (RuleCode, Title, Category, Severity, IsEnabled, Description)
                VALUES (@RuleCode, @Title, @Category, @Severity, @IsEnabled, @Description);";

            var defaultRules = new[]
            {
                new { RuleCode = "CS-ERR-001", Title = "Route Pattern Mutation", Category = "HTTP Routing", Severity = "Critical", IsEnabled = 1, Description = "Blocks unversioned URL path changes on controller actions." },
                new { RuleCode = "CS-ERR-002", Title = "HTTP Verb Shift", Category = "HTTP Routing", Severity = "Critical", IsEnabled = 1, Description = "Detects [HttpGet] to [HttpPost] mutations that cause HTTP 405 rejections." },
                new { RuleCode = "CS-ERR-004", Title = "Parameter Type Shift", Category = "DTO Schema", Severity = "Breaking", IsEnabled = 1, Description = "Flags primitive type shifts (e.g., int to string) across public contracts." },
                new { RuleCode = "CS-ERR-005", Title = "Nullability Strictened", Category = "DTO Schema", Severity = "Warning", IsEnabled = 1, Description = "Warns when optional nullable fields (string?) become required non-nullable." },
                new { RuleCode = "CS-ERR-006", Title = "DTO Property Deletion", Category = "Blast Radius", Severity = "Critical", IsEnabled = 1, Description = "Halts commits when public DTO properties required by downstream consumers are removed." }
            };

            foreach (var r in defaultRules)
            {
                await connection.ExecuteAsync(seedRulesSql, r);
            }
        }

        // Seed ConsumerSubscriptions (Repository #4)
        var consumerCount = await connection.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM ConsumerSubscriptions;");
        if (consumerCount == 0)
        {
            const string seedConsumerSql = @"
                INSERT INTO ConsumerSubscriptions (ConsumerServiceName, ProducerRoute, RequiredFields, OwnerTeam, ContactEmail, UpdatedAt)
                VALUES (@ConsumerServiceName, @ProducerRoute, @RequiredFields, @OwnerTeam, @ContactEmail, @UpdatedAt);";

            var defaultConsumers = new[]
            {
                new { ConsumerServiceName = "MobileCheckoutApp (iOS/Android)", ProducerRoute = "/api/orders/checkout", RequiredFields = "OrderId, CustomerId, TotalAmount, Currency", OwnerTeam = "Mobile Platform Team", ContactEmail = "mobile@codescout.io", UpdatedAt = DateTime.UtcNow.AddHours(-3).ToString("o") },
                new { ConsumerServiceName = "LedgerSettlementWorker", ProducerRoute = "/api/v1/billing", RequiredFields = "TransactionId, InvoiceAmount, MerchantId", OwnerTeam = "FinTech Core Team", ContactEmail = "fintech@codescout.io", UpdatedAt = DateTime.UtcNow.AddHours(-5).ToString("o") },
                new { ConsumerServiceName = "FulfillmentDispatchEngine", ProducerRoute = "/api/inventory/sync", RequiredFields = "SkuCode, WarehouseId, AvailableQty", OwnerTeam = "Logistics Engineering", ContactEmail = "logistics@codescout.io", UpdatedAt = DateTime.UtcNow.AddDays(-1).ToString("o") }
            };

            foreach (var c in defaultConsumers)
            {
                await connection.ExecuteAsync(seedConsumerSql, c);
            }
        }

        // Seed AuditIncidents (Repository #5)
        var incidentCount = await connection.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM AuditIncidents;");
        if (incidentCount == 0)
        {
            const string seedIncidentSql = @"
                INSERT INTO AuditIncidents (ServiceName, RuleCode, ViolatedField, Severity, DetectedBy, ResolutionStatus, DetectedAt)
                VALUES (@ServiceName, @RuleCode, @ViolatedField, @Severity, @DetectedBy, @ResolutionStatus, @DetectedAt);";

            var defaultIncidents = new[]
            {
                new { ServiceName = "OrderCheckoutService", RuleCode = "CS-ERR-006", ViolatedField = "CustomerId (Deleted by AI Refactor)", Severity = "Critical", DetectedBy = "Roslyn AST Pre-Commit Guard", ResolutionStatus = "Blocked Commit", DetectedAt = DateTime.UtcNow.AddMinutes(-35).ToString("o") },
                new { ServiceName = "BillingGateway", RuleCode = "CS-ERR-004", ViolatedField = "InvoiceAmount (decimal -> string)", Severity = "Breaking", DetectedBy = "VS Code Live Buffer Sentry", ResolutionStatus = "Auto-Healed", DetectedAt = DateTime.UtcNow.AddHours(-4).ToString("o") }
            };

            foreach (var inc in defaultIncidents)
            {
                await connection.ExecuteAsync(seedIncidentSql, inc);
            }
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
