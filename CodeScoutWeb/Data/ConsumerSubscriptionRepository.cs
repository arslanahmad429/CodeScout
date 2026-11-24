using Dapper;
using CodeScoutWeb.Models;

namespace CodeScoutWeb.Data;

/// <summary>
/// Repository #4: Downstream Consumer Subscriptions Repository (Blast Radius Topology)
/// Inherits from GenericRepository&lt;ConsumerSubscription&gt; and adds route filtering queries.
/// </summary>
public interface IConsumerSubscriptionRepository : IGenericRepository<ConsumerSubscription>
{
    Task<IEnumerable<ConsumerSubscription>> GetByProducerRouteAsync(string route);
}

public class ConsumerSubscriptionRepository : GenericRepository<ConsumerSubscription>, IConsumerSubscriptionRepository
{
    public ConsumerSubscriptionRepository(IDbConnectionFactory connectionFactory) : base(connectionFactory)
    {
    }

    public async Task<IEnumerable<ConsumerSubscription>> GetByProducerRouteAsync(string route)
    {
        using var connection = ConnectionFactory.CreateConnection();
        const string sql = @"
            SELECT * FROM ConsumerSubscriptions
            WHERE LOWER(ProducerRoute) LIKE LOWER(@Route)
            ORDER BY Id DESC;";
        return await connection.QueryAsync<ConsumerSubscription>(sql, new { Route = $"%{route.Trim()}%" });
    }
}
