using StackExchange.Redis;
using System.Text.Json;
using Vortex.DTOs.Response;

namespace Vortex.Middlewares;

public class RateLimitingMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly string[] AuthPrefixes        = ["/api/v1/auth"];
    private static readonly string[] UserScopedPrefixes  = ["/api/v1/accounts", "/api/v1/transfers", "/api/v1/transactions"];

    private const int AuthMaxRequests = 10;
    private const int UserMaxRequests = 30;

    private readonly RequestDelegate _next;

    public RateLimitingMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? string.Empty;

        if (path.StartsWith("/api/v1/platform", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        string redisKey;
        int    maxRequests;

        if (AuthPrefixes.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
        {
            var ip    = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var minute = DateTime.UtcNow.ToString("yyyy-MM-dd-HH-mm");
            redisKey   = $"ratelimit:ip:{ip}:{minute}";
            maxRequests = AuthMaxRequests;
        }
        else if (UserScopedPrefixes.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
        {
            var tenantId = context.User.FindFirst("tenant_id")?.Value;
            var userId   = context.User.FindFirst("user_id")?.Value;

            if (tenantId is null || userId is null)
            {
                await _next(context);
                return;
            }

            var minute  = DateTime.UtcNow.ToString("yyyy-MM-dd-HH-mm");
            redisKey    = $"ratelimit:user:{tenantId}:{userId}:{minute}";
            maxRequests = UserMaxRequests;
        }
        else
        {
            await _next(context);
            return;
        }

        var redis        = context.RequestServices.GetRequiredService<IConnectionMultiplexer>();
        var db           = redis.GetDatabase();
        var currentCount = await db.StringIncrementAsync(redisKey);

        if (currentCount == 1)
            await db.KeyExpireAsync(redisKey, TimeSpan.FromSeconds(60));

        context.Response.Headers["X-RateLimit-Limit"]     = maxRequests.ToString();
        context.Response.Headers["X-RateLimit-Remaining"] = Math.Max(0, maxRequests - (int)currentCount).ToString();

        if (currentCount > maxRequests)
        {
            context.Response.StatusCode  = StatusCodes.Status429TooManyRequests;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(
                ApiResponse<object>.Fail("RATE_LIMIT_EXCEEDED",
                    $"Too many requests. Maximum {maxRequests} per minute."),
                JsonOptions);
            return;
        }

        await _next(context);
    }
}
