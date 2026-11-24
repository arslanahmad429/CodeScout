using System.Data;
using System.Reflection;
using Dapper;
using CodeScoutWeb.Models;

namespace CodeScoutWeb.Data;

/// <summary>
/// Generic Repository Interface (Submission 3 Requirement #2: Generic Repo Pattern)
/// Provides reusable asynchronous CRUD operations for any domain entity T using Dapper.
/// </summary>
public interface IGenericRepository<T> where T : class
{
    Task<IEnumerable<T>> GetAllAsync();
    Task<T?> GetByIdAsync(int id);
    Task<int> CreateAsync(T entity);
    Task<bool> UpdateAsync(T entity);
    Task<bool> DeleteAsync(int id);
    Task<int> CountAsync();
}

/// <summary>
/// Concrete Generic Repository using Dapper Micro-ORM and Reflection metadata.
/// Dynamically constructs parameterized SQL queries for any entity decorated with [TableName].
/// </summary>
public class GenericRepository<T> : IGenericRepository<T> where T : class
{
    protected readonly IDbConnectionFactory ConnectionFactory;
    protected readonly string TableName;
    protected readonly string PrimaryKeyColumn;
    private readonly PropertyInfo[] _writableProperties;

    public GenericRepository(IDbConnectionFactory connectionFactory)
    {
        ConnectionFactory = connectionFactory;

        var type = typeof(T);
        var tableAttr = type.GetCustomAttribute<TableNameAttribute>();
        TableName = tableAttr?.Name ?? $"{type.Name}s";

        var allProps = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                           .Where(p => p.CanRead && p.CanWrite)
                           .ToArray();

        var pkProp = allProps.FirstOrDefault(p => p.GetCustomAttribute<PrimaryKeyAttribute>() != null)
                     ?? allProps.FirstOrDefault(p => p.Name.Equals("Id", StringComparison.OrdinalIgnoreCase));

        PrimaryKeyColumn = pkProp?.Name ?? "Id";
        _writableProperties = allProps
            .Where(p => !p.Name.Equals(PrimaryKeyColumn, StringComparison.OrdinalIgnoreCase))
            .ToArray();
    }

    public virtual async Task<IEnumerable<T>> GetAllAsync()
    {
        using var connection = ConnectionFactory.CreateConnection();
        string sql = $"SELECT * FROM {TableName} ORDER BY {PrimaryKeyColumn} DESC;";
        return await connection.QueryAsync<T>(sql);
    }

    public virtual async Task<T?> GetByIdAsync(int id)
    {
        using var connection = ConnectionFactory.CreateConnection();
        string sql = $"SELECT * FROM {TableName} WHERE {PrimaryKeyColumn} = @Id LIMIT 1;";
        return await connection.QueryFirstOrDefaultAsync<T>(sql, new { Id = id });
    }

    public virtual async Task<int> CreateAsync(T entity)
    {
        using var connection = ConnectionFactory.CreateConnection();
        var columns = string.Join(", ", _writableProperties.Select(p => p.Name));
        var parameters = string.Join(", ", _writableProperties.Select(p => "@" + p.Name));

        string sql = $@"
            INSERT INTO {TableName} ({columns})
            VALUES ({parameters});
            SELECT last_insert_rowid();";

        return await connection.ExecuteScalarAsync<int>(sql, BuildParameterObject(entity, includePk: false));
    }

    public virtual async Task<bool> UpdateAsync(T entity)
    {
        using var connection = ConnectionFactory.CreateConnection();
        var setClauses = string.Join(", ", _writableProperties.Select(p => $"{p.Name} = @{p.Name}"));

        string sql = $@"
            UPDATE {TableName}
            SET {setClauses}
            WHERE {PrimaryKeyColumn} = @{PrimaryKeyColumn};";

        var rowsAffected = await connection.ExecuteAsync(sql, BuildParameterObject(entity, includePk: true));
        return rowsAffected > 0;
    }

    public virtual async Task<bool> DeleteAsync(int id)
    {
        using var connection = ConnectionFactory.CreateConnection();
        string sql = $"DELETE FROM {TableName} WHERE {PrimaryKeyColumn} = @Id;";
        var rowsAffected = await connection.ExecuteAsync(sql, new { Id = id });
        return rowsAffected > 0;
    }

    public virtual async Task<int> CountAsync()
    {
        using var connection = ConnectionFactory.CreateConnection();
        string sql = $"SELECT COUNT(1) FROM {TableName};";
        return await connection.ExecuteScalarAsync<int>(sql);
    }

    protected DynamicParameters BuildParameterObject(T entity, bool includePk)
    {
        var dynParams = new DynamicParameters();
        foreach (var prop in _writableProperties)
        {
            var val = prop.GetValue(entity);
            if (val is DateTime dt)
            {
                dynParams.Add(prop.Name, dt.ToString("o"));
            }
            else if (val is bool b)
            {
                dynParams.Add(prop.Name, b ? 1 : 0);
            }
            else
            {
                dynParams.Add(prop.Name, val);
            }
        }

        if (includePk)
        {
            var pkProp = typeof(T).GetProperty(PrimaryKeyColumn);
            dynParams.Add(PrimaryKeyColumn, pkProp?.GetValue(entity));
        }

        return dynParams;
    }
}
