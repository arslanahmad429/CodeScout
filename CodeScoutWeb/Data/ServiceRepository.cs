using Dapper;
using CodeScoutWeb.Models;

namespace CodeScoutWeb.Data;

public interface IServiceRepository
{
    Task<IEnumerable<MonitoredService>> GetAllAsync();
    Task<IEnumerable<MonitoredService>> GetByUserIdAsync(int userId);
    Task<MonitoredService?> GetByIdAsync(int id);
    Task<int> CreateAsync(MonitoredService service);
    Task<bool> UpdateAsync(MonitoredService service);
    Task<bool> DeleteAsync(int id);
}

public class ServiceRepository : IServiceRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public ServiceRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IEnumerable<MonitoredService>> GetAllAsync()
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            SELECT Id, UserId, ServiceName, BaseRoute, TechStack, Status, Description, UpdatedAt 
            FROM MonitoredServices 
            ORDER BY Id DESC;";
        return await connection.QueryAsync<MonitoredService>(sql);
    }

    public async Task<IEnumerable<MonitoredService>> GetByUserIdAsync(int userId)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            SELECT Id, UserId, ServiceName, BaseRoute, TechStack, Status, Description, UpdatedAt 
            FROM MonitoredServices 
            WHERE UserId = @UserId 
            ORDER BY Id DESC;";
        return await connection.QueryAsync<MonitoredService>(sql, new { UserId = userId });
    }

    public async Task<MonitoredService?> GetByIdAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            SELECT Id, UserId, ServiceName, BaseRoute, TechStack, Status, Description, UpdatedAt 
            FROM MonitoredServices 
            WHERE Id = @Id;";
        return await connection.QueryFirstOrDefaultAsync<MonitoredService>(sql, new { Id = id });
    }

    public async Task<int> CreateAsync(MonitoredService service)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            INSERT INTO MonitoredServices (UserId, ServiceName, BaseRoute, TechStack, Status, Description, UpdatedAt)
            VALUES (@UserId, @ServiceName, @BaseRoute, @TechStack, @Status, @Description, @UpdatedAt);
            SELECT last_insert_rowid();";

        return await connection.ExecuteScalarAsync<int>(sql, new
        {
            service.UserId,
            service.ServiceName,
            service.BaseRoute,
            service.TechStack,
            service.Status,
            service.Description,
            UpdatedAt = DateTime.UtcNow.ToString("o")
        });
    }

    public async Task<bool> UpdateAsync(MonitoredService service)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            UPDATE MonitoredServices 
            SET ServiceName = @ServiceName,
                BaseRoute = @BaseRoute,
                TechStack = @TechStack,
                Status = @Status,
                Description = @Description,
                UpdatedAt = @UpdatedAt
            WHERE Id = @Id;";

        var rowsAffected = await connection.ExecuteAsync(sql, new
        {
            service.ServiceName,
            service.BaseRoute,
            service.TechStack,
            service.Status,
            service.Description,
            UpdatedAt = DateTime.UtcNow.ToString("o"),
            service.Id
        });

        return rowsAffected > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "DELETE FROM MonitoredServices WHERE Id = @Id;";
        var rowsAffected = await connection.ExecuteAsync(sql, new { Id = id });
        return rowsAffected > 0;
    }
}
