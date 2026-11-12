using System.Data;
using Microsoft.Data.Sqlite;

namespace CodeScoutWeb.Data;

public interface IDbConnectionFactory
{
    IDbConnection CreateConnection();
}

public class SqliteConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;

    public SqliteConnectionFactory(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var configured = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(configured))
        {
            var dbPath = Path.Combine(environment.ContentRootPath, "codescout_data.db");
            _connectionString = $"Data Source={dbPath}";
        }
        else
        {
            _connectionString = configured;
        }
    }

    public IDbConnection CreateConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }
}
