using Dapper;
using Microsoft.Data.SqlClient;
using Core.Interfaces;

namespace Infrastructure.Extractors;

public class DatabaseExtractor<T> : IExtractor<T>
{
    private readonly string _connection;
    private readonly string _query;

    public DatabaseExtractor(string connectionString, string query)
    {
        _connection = connectionString;
        _query = query;
    }

    public async Task<IEnumerable<T>> ExtractAsync(CancellationToken cancellationToken = default)
    {
        using var conn = new SqlConnection(_connection);
        await conn.OpenAsync(cancellationToken);
        var result = await conn.QueryAsync<T>(_query);
        return result;
    }
}
