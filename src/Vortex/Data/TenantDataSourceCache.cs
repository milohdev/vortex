using System.Collections.Concurrent;
using Npgsql;

namespace Vortex.Data;

public class TenantDataSourceCache
{
    private readonly ConcurrentDictionary<string, NpgsqlDataSource> _cache = new();

    public NpgsqlDataSource GetOrCreate(string connectionString)
    {
        return _cache.GetOrAdd(connectionString, cs =>
            new NpgsqlDataSourceBuilder(cs).Build());
    }
}
