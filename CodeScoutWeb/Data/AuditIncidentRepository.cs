using Dapper;
using CodeScoutWeb.Models;

namespace CodeScoutWeb.Data;

/// <summary>
/// Repository #5: Pre-Commit & Live AST Audit Incident Log Repository
/// Inherits from GenericRepository&lt;AuditIncident&gt; and provides audit telemetry queries.
/// </summary>
public interface IAuditIncidentRepository : IGenericRepository<AuditIncident>
{
    Task<IEnumerable<AuditIncident>> GetRecentIncidentsAsync(int limit = 10);
    Task<bool> ResolveIncidentAsync(int id, string resolutionStatus);
}

public class AuditIncidentRepository : GenericRepository<AuditIncident>, IAuditIncidentRepository
{
    public AuditIncidentRepository(IDbConnectionFactory connectionFactory) : base(connectionFactory)
    {
    }

    public async Task<IEnumerable<AuditIncident>> GetRecentIncidentsAsync(int limit = 10)
    {
        using var connection = ConnectionFactory.CreateConnection();
        const string sql = "SELECT * FROM AuditIncidents ORDER BY Id DESC LIMIT @Limit;";
        return await connection.QueryAsync<AuditIncident>(sql, new { Limit = limit });
    }

    public async Task<bool> ResolveIncidentAsync(int id, string resolutionStatus)
    {
        using var connection = ConnectionFactory.CreateConnection();
        const string sql = "UPDATE AuditIncidents SET ResolutionStatus = @Status WHERE Id = @Id;";
        var rows = await connection.ExecuteAsync(sql, new { Status = resolutionStatus, Id = id });
        return rows > 0;
    }
}
