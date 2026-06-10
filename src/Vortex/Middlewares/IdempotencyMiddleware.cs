namespace Vortex.Middlewares;

public class IdempotencyMiddleware
{
    private readonly RequestDelegate _next;

    public IdempotencyMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        // TODO (B3): check Redis for Idempotency-Key header; return cached response if found.
        await _next(context);
    }
}
