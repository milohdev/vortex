using System.Text;
using System.Text.Json;
using StackExchange.Redis;
using Vortex.DTOs.Response;

namespace Vortex.Middlewares;

public class IdempotencyMiddleware
{
    private const string HeaderName      = "Idempotency-Key";
    private const string InProgress      = "in-progress";
    private const string CompletedPrefix = "completed:";
    private static readonly TimeSpan Ttl = TimeSpan.FromHours(24);
    private static readonly HashSet<string> MutableMethods =
        new(StringComparer.OrdinalIgnoreCase) { "POST", "PUT", "PATCH", "DELETE" };
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly string[] SkippedPrefixes =
        ["/api/v1/auth", "/api/v1/platform", "/swagger", "/scalar", "/openapi", "/api/v1/health", "/api/v1/tenants/config", "/api/v1/assistant"];

    private readonly RequestDelegate        _next;
    private readonly IConnectionMultiplexer _redis;

    public IdempotencyMiddleware(RequestDelegate next, IConnectionMultiplexer redis)
    {
        _next  = next;
        _redis = redis;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? string.Empty;
        if (!MutableMethods.Contains(context.Request.Method) ||
            SkippedPrefixes.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
        {
            await _next(context);
            return;
        }

        var idempotencyKey = context.Request.Headers[HeaderName].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            await WriteApiResponseAsync(context, StatusCodes.Status400BadRequest,
                ApiResponse<object>.Fail("MISSING_IDEMPOTENCY_KEY", "Header Idempotency-Key is required"));
            return;
        }

        var tenantId = context.User.FindFirst("tenant_id")?.Value ?? "anon";
        var userId   = context.User.FindFirst("user_id")?.Value   ?? "anon";
        var redisKey = $"idempotency:{tenantId}:{userId}:{idempotencyKey}";

        var db       = _redis.GetDatabase();
        var acquired = await db.StringSetAsync(redisKey, InProgress, Ttl, When.NotExists);

        if (!acquired)
        {
            var existing = await db.StringGetAsync(redisKey);
            if (existing.HasValue && ((string)existing!).StartsWith(CompletedPrefix, StringComparison.Ordinal))
            {
                await ReplayCachedResponseAsync(context, (string)existing!);
                return;
            }

            await WriteApiResponseAsync(context, StatusCodes.Status409Conflict,
                ApiResponse<object>.Fail("CONFLICT", "Transaction is already being processed"));
            return;
        }

        var originalBody = context.Response.Body;
        using var buffer = new MemoryStream();
        context.Response.Body = buffer;

        try
        {
            await _next(context);
        }
        catch
        {
            await db.KeyDeleteAsync(redisKey);
            context.Response.Body = originalBody;
            throw;
        }

        buffer.Position = 0;
        var responseBody = await new StreamReader(buffer).ReadToEndAsync();
        var statusCode   = context.Response.StatusCode;

        if (statusCode is >= 200 and < 300)
            await db.StringSetAsync(redisKey, $"{CompletedPrefix}{statusCode}:{responseBody}", Ttl);
        else
            await db.KeyDeleteAsync(redisKey);

        context.Response.Body = originalBody;
        buffer.Position = 0;
        await buffer.CopyToAsync(originalBody);
    }

    private static async Task ReplayCachedResponseAsync(HttpContext context, string cached)
    {
        var firstColon = cached.IndexOf(':', CompletedPrefix.Length);
        var statusCode = int.Parse(cached[CompletedPrefix.Length..firstColon]);
        var body       = cached[(firstColon + 1)..];

        context.Response.StatusCode  = statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(body, Encoding.UTF8);
    }

    private static async Task WriteApiResponseAsync(HttpContext context, int status, ApiResponse<object> response)
    {
        context.Response.StatusCode  = status;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(response, JsonOptions);
    }
}
