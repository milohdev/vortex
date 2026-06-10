namespace Vortex.Middlewares;

public class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;

    public RateLimitingMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        // TODO (B3): Redis-backed per-IP / per-user rate limiting.
        await _next(context);
    }
}
