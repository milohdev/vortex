using System.Net;
using Vortex.DTOs.Response;
using Vortex.Exceptions;

namespace Vortex.Middlewares;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate                    _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next   = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (NotFoundException ex)           { await WriteErrorAsync(context, HttpStatusCode.NotFound,              "NOT_FOUND",          ex.Message); }
        catch (DuplicateException ex)          { await WriteErrorAsync(context, HttpStatusCode.Conflict,             "DUPLICATE",          ex.Message); }
        catch (InsufficientFundsException ex)  { await WriteErrorAsync(context, HttpStatusCode.UnprocessableEntity, "INSUFFICIENT_FUNDS", ex.Message); }
        catch (InactiveAccountException ex)    { await WriteErrorAsync(context, HttpStatusCode.UnprocessableEntity, "INACTIVE_ACCOUNT",   ex.Message); }
        catch (UnauthorizedTenantException ex) { await WriteErrorAsync(context, HttpStatusCode.Forbidden,           "UNAUTHORIZED_TENANT", ex.Message); }
        catch (DomainException ex)             { await WriteErrorAsync(context, HttpStatusCode.BadRequest,          "DOMAIN_ERROR",       ex.Message); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception for {Path}", context.Request.Path);
            await WriteErrorAsync(context, HttpStatusCode.InternalServerError, "INTERNAL_ERROR", "An unexpected error occurred.");
        }
    }

    private static async Task WriteErrorAsync(HttpContext ctx, HttpStatusCode status, string code, string message)
    {
        ctx.Response.StatusCode  = (int)status;
        ctx.Response.ContentType = "application/json";
        await ctx.Response.WriteAsJsonAsync(ApiResponse<object>.Fail(code, message));
    }
}
