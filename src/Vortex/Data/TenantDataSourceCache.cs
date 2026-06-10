using System.Collections.Concurrent;
using Npgsql;
using Vortex.Enums;

namespace Vortex.Data;

// Singleton — caches one NpgsqlDataSource (connection pool) per tenant connection string.
// Creating a NpgsqlDataSource per-request would spawn a new pool each time, exhausting connections.
public class TenantDataSourceCache
{
    private readonly ConcurrentDictionary<string, NpgsqlDataSource> _cache = new();

    public NpgsqlDataSource GetOrCreate(string connectionString) =>
        _cache.GetOrAdd(connectionString, cs =>
            new NpgsqlDataSourceBuilder(cs)
                .MapEnum<UserRole>("user_role")
                .MapEnum<AccountStatus>("account_status")
                .MapEnum<Currency>("currency_type")
                .MapEnum<TransactionType>("transaction_type")
                .MapEnum<TransactionStatus>("transaction_status")
                .Build());
}
