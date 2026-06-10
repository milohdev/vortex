using System.Text;
using System.Text.Json;
using StackExchange.Redis;
using Vortex.DTOs.Response;

namespace Vortex.Middlewares;

public class IdempotencyMiddleware(RequestDelegate next, IConnectionMultiplexer redis)
{
    private const string HeaderName = "Idempotency-Key";
    private const string InProgress = "in-progress";
    private const string CompletedPrefix = "completed:";
    private static readonly TimeSpan Ttl = TimeSpan.FromHours(24);
    private static readonly HashSet<string> MutableMethods =
        new(StringComparer.OrdinalIgnoreCase) { "POST", "PUT", "PATCH", "DELETE" };
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task InvokeAsync(HttpContext context)
    {
        // 1. Only act on mutating methods.
        if (!MutableMethods.Contains(context.Request.Method))
        {
            await next(context);
            return;
        }

        // 2. Require the Idempotency-Key header.
        var idempotencyKey = context.Request.Headers[HeaderName].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            await WriteApiResponseAsync(
                context,
                StatusCodes.Status400BadRequest,
                ApiResponse<object>.Fail("MISSING_IDEMPOTENCY_KEY", "Header Idempotency-Key is required"));
            return;
        }

        // 3 & 4. Build the Redis key from the authenticated identity (falling back to "anon").
        var tenantId = context.User.FindFirst("tenant_id")?.Value ?? "anon";
        var userId = context.User.FindFirst("user_id")?.Value ?? "anon";
        var redisKey = $"idempotency:{tenantId}:{userId}:{idempotencyKey}";

        var db = redis.GetDatabase();

        // 5. Atomically claim the key. If we win, it didn't exist before → proceed.
        var acquired = await db.StringSetAsync(redisKey, InProgress, Ttl, When.NotExists);
        if (!acquired)
        {
            var existing = await db.StringGetAsync(redisKey);

            if (existing.HasValue && ((string)existing!).StartsWith(CompletedPrefix, StringComparison.Ordinal))
            {
                await ReplayCachedResponseAsync(context, (string)existing!);
                return;
            }

            // Either still in-progress, or it expired between SET and GET — treat as concurrent.
            await WriteApiResponseAsync(
                context,
                StatusCodes.Status409Conflict,
                ApiResponse<object>.Fail("CONFLICT", "Transaction is already being processed"));
            return;
        }

        // 6. Run downstream while capturing the response body.
        var originalBody = context.Response.Body;
        using var buffer = new MemoryStream();
        context.Response.Body = buffer;

        try
        {
            await next(context);
        }
        catch
        {
            // Downstream failed — release the lock so the request can be retried.
            await db.KeyDeleteAsync(redisKey);
            context.Response.Body = originalBody;
            throw;
        }

        buffer.Position = 0;
        var responseBody = await new StreamReader(buffer).ReadToEndAsync();
        var statusCode = context.Response.StatusCode;

        if (statusCode is >= 200 and < 300)
        {
            await db.StringSetAsync(redisKey, $"{CompletedPrefix}{statusCode}:{responseBody}", Ttl);
        }
        else
        {
            // Don't cache failures; free the key for a retry.
            await db.KeyDeleteAsync(redisKey);
        }

        // Write the captured body back to the original stream.
        context.Response.Body = originalBody;
        buffer.Position = 0;
        await buffer.CopyToAsync(originalBody);
    }

    private static async Task ReplayCachedResponseAsync(HttpContext context, string cached)
    {
        // Stored as "completed:{statusCode}:{body}". Body may contain ':' (JSON), so split only twice.
        var withoutPrefix = cached[CompletedPrefix.Length..];
        var separator = withoutPrefix.IndexOf(':');
        var statusCode = int.Parse(withoutPrefix[..separator]);
        var body = withoutPrefix[(separator + 1)..];

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(body);
    }

    private static async Task WriteApiResponseAsync<T>(HttpContext context, int statusCode, ApiResponse<T> payload)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions));
    }
}