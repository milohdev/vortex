using StackExchange.Redis;

namespace Vortex.Services;

public class RedisIdempotencyService
{
    private readonly IConnectionMultiplexer _redis;

    public RedisIdempotencyService(IConnectionMultiplexer redis) => _redis = redis;

    public async Task<string?> GetAsync(string key)
    {
        var db = _redis.GetDatabase();
        return await db.StringGetAsync($"idempotency:{key}");
    }

    public async Task SetAsync(string key, string value, TimeSpan expiry)
    {
        var db = _redis.GetDatabase();
        await db.StringSetAsync($"idempotency:{key}", value, expiry);
    }
}
