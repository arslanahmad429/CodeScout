using Dapper;
using CodeScoutWeb.Models;

namespace CodeScoutWeb.Data;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByIdAsync(int id);
    Task<int> CreateAsync(User user);
}

public class UserRepository : IUserRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public UserRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"SELECT Id, FullName, Email, PasswordHash, Role, CreatedAt 
                             FROM Users 
                             WHERE LOWER(Email) = LOWER(@Email) 
                             LIMIT 1;";
        return await connection.QueryFirstOrDefaultAsync<User>(sql, new { Email = email.Trim() });
    }

    public async Task<User?> GetByIdAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"SELECT Id, FullName, Email, PasswordHash, Role, CreatedAt 
                             FROM Users 
                             WHERE Id = @Id 
                             LIMIT 1;";
        return await connection.QueryFirstOrDefaultAsync<User>(sql, new { Id = id });
    }

    public async Task<int> CreateAsync(User user)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            INSERT INTO Users (FullName, Email, PasswordHash, Role, CreatedAt)
            VALUES (@FullName, @Email, @PasswordHash, @Role, @CreatedAt);
            SELECT last_insert_rowid();";

        return await connection.ExecuteScalarAsync<int>(sql, new
        {
            user.FullName,
            Email = user.Email.Trim().ToLowerInvariant(),
            user.PasswordHash,
            user.Role,
            CreatedAt = user.CreatedAt.ToString("o")
        });
    }
}
