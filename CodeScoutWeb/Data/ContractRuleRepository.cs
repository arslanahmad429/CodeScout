using Dapper;
using CodeScoutWeb.Models;

namespace CodeScoutWeb.Data;

/// <summary>
/// Repository #3: Roslyn AST Invariant Rules Repository
/// Inherits from GenericRepository&lt;ContractRule&gt; and adds rule-specific Dapper queries.
/// </summary>
public interface IContractRuleRepository : IGenericRepository<ContractRule>
{
    Task<ContractRule?> GetByRuleCodeAsync(string ruleCode);
    Task<bool> ToggleRuleStatusAsync(int id);
}

public class ContractRuleRepository : GenericRepository<ContractRule>, IContractRuleRepository
{
    public ContractRuleRepository(IDbConnectionFactory connectionFactory) : base(connectionFactory)
    {
    }

    public async Task<ContractRule?> GetByRuleCodeAsync(string ruleCode)
    {
        using var connection = ConnectionFactory.CreateConnection();
        const string sql = "SELECT * FROM ContractRules WHERE UPPER(RuleCode) = UPPER(@RuleCode) LIMIT 1;";
        return await connection.QueryFirstOrDefaultAsync<ContractRule>(sql, new { RuleCode = ruleCode.Trim() });
    }

    public async Task<bool> ToggleRuleStatusAsync(int id)
    {
        using var connection = ConnectionFactory.CreateConnection();
        const string sql = @"
            UPDATE ContractRules
            SET IsEnabled = CASE WHEN IsEnabled = 1 THEN 0 ELSE 1 END
            WHERE Id = @Id;";
        var rows = await connection.ExecuteAsync(sql, new { Id = id });
        return rows > 0;
    }
}
