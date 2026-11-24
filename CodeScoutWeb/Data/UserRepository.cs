using Dapper;
using CodeScoutWeb.Models;

namespace CodeScoutWeb.Data;

/// <summary>
/// Repository #1: User Identity Repository
/// Inherits from GenericRepository&lt;User&gt; and provides customized Identity lookups.
/// </summary>
public interface IUserRepository : IGenericRepository<User>
{
    Task<User?> GetByEmailAsync(string email);
    Task<bool> EmailExistsAsync(string email);
}

public class UserRepository : GenericRepository<User>, IUserRepository
{
    public UserRepository(IDbConnectionFactory connectionFactory) : base(connectionFactory)
    {
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        using var connection = ConnectionFactory.CreateConnection();
        const string sql = @"SELECT * FROM Users WHERE LOWER(Email) = LOWER(@Email) LIMIT 1;";
        return await connection.QueryFirstOrDefaultAsync<User>(sql, new { Email = email.Trim() });
    }

    public async Task<bool> EmailExistsAsync(string email)
    {
        using var connection = ConnectionFactory.CreateConnection();
        const string sql = @"SELECT COUNT(1) FROM Users WHERE LOWER(Email) = LOWER(@Email);";
        var count = await connection.ExecuteScalarAsync<int>(sql, new { Email = email.Trim() });
        return count > 0;
    }

    public override async Task<int> CreateAsync(User user)
    {
        user.Email = user.Email.Trim().ToLowerInvariant();
        return await base.CreateAsync(user);
    }
}
