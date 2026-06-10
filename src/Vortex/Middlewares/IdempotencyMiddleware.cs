using System.Text;
using System.Text.Json;
using StackExchange.Redis;
using Vortex.DTOs.Response;

namespace Vortex.Middlewares;

public class IdempotencyMiddleware(RequestDelegate next, IConnectionMultiplexer redis)
{
    private static readonly string[] IdempotentMethods = ["POST", "PUT", "PATCH"];

    public async Task InvokeAsync(HttpContext context)
    {
        if (!IdempotentMethods.Contains(context.Request.Method))
        {
            await next(context);
            return;
        }

        var idempotencyKey = context.Request.Headers["Idempotency-Key"].FirstOrDefault();
        if (string.IsNullOrEmpty(idempotencyKey))
        {
            await next(context);
            return;
        }

        var db = redis.GetDatabase();
        var cacheKey = $"idempotency:{idempotencyKey}";

        var cached = await db.StringGetAsync(cacheKey);
        if (cached.HasValue)
        {
            context.Response.StatusCode = StatusCodes.Status200OK;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(cached!);
            return;
        }

        var bodyStream = new MemoryStream();
        var originalBody = context.Response.Body;
        context.Response.Body = bodyStream;

        await next(context);

        bodyStream.Seek(0, SeekOrigin.Begin);
        var responseBody = await new StreamReader(bodyStream).ReadToEndAsync();
        bodyStream.Seek(0, SeekOrigin.Begin);
        await bodyStream.CopyToAsync(originalBody);
        context.Response.Body = originalBody;

        if (context.Response.StatusCode is >= 200 and < 300)
            await db.StringSetAsync(cacheKey, responseBody, TimeSpan.FromHours(24));
    }
}
