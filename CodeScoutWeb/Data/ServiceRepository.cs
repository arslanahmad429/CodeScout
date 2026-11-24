using Dapper;
using CodeScoutWeb.Models;

namespace CodeScoutWeb.Data;

/// <summary>
/// Repository #2: Monitored Microservices Repository
/// Inherits from GenericRepository&lt;MonitoredService&gt; and provides search/filter queries for AJAX.
/// </summary>
public interface IServiceRepository : IGenericRepository<MonitoredService>
{
    Task<IEnumerable<MonitoredService>> GetByUserIdAsync(int userId);
    Task<IEnumerable<MonitoredService>> SearchServicesAsync(string? query, string? statusFilter);
    Task<bool> UpdateStatusAsync(int id, string status);
}

public class ServiceRepository : GenericRepository<MonitoredService>, IServiceRepository
{
    public ServiceRepository(IDbConnectionFactory connectionFactory) : base(connectionFactory)
    {
    }

    public async Task<IEnumerable<MonitoredService>> GetByUserIdAsync(int userId)
    {
        using var connection = ConnectionFactory.CreateConnection();
        const string sql = @"
            SELECT * FROM MonitoredServices 
            WHERE UserId = @UserId 
            ORDER BY Id DESC;";
        return await connection.QueryAsync<MonitoredService>(sql, new { UserId = userId });
    }

    public async Task<IEnumerable<MonitoredService>> SearchServicesAsync(string? query, string? statusFilter)
    {
        using var connection = ConnectionFactory.CreateConnection();
        var sql = "SELECT * FROM MonitoredServices WHERE 1=1";
        var parameters = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(query))
        {
            sql += " AND (LOWER(ServiceName) LIKE LOWER(@Query) OR LOWER(BaseRoute) LIKE LOWER(@Query) OR LOWER(TechStack) LIKE LOWER(@Query))";
            parameters.Add("Query", $"%{query.Trim()}%");
        }

        if (!string.IsNullOrWhiteSpace(statusFilter) && !statusFilter.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            sql += " AND LOWER(Status) = LOWER(@Status)";
            parameters.Add("Status", statusFilter.Trim());
        }

        sql += " ORDER BY Id DESC;";
        return await connection.QueryAsync<MonitoredService>(sql, parameters);
    }

    public async Task<bool> UpdateStatusAsync(int id, string status)
    {
        using var connection = ConnectionFactory.CreateConnection();
        const string sql = @"
            UPDATE MonitoredServices 
            SET Status = @Status, UpdatedAt = @UpdatedAt 
            WHERE Id = @Id;";
        var rows = await connection.ExecuteAsync(sql, new
        {
            Status = status,
            UpdatedAt = DateTime.UtcNow.ToString("o"),
            Id = id
        });
        return rows > 0;
    }
}
