using System.Text;
using System.Text.Json;
using StackExchange.Redis;
using Vortex.DTOs.Response;

namespace Vortex.Middlewares;

public class IdempotencyMiddleware(RequestDelegate next, IConnectionMultiplexer redis)
{
    private readonly RequestDelegate _next;

    public IdempotencyMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        await _next(context);
    }
}
