using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Vortex.Data;
using Vortex.DTOs.Response;
using Vortex.Interfaces;

namespace Vortex.Middlewares;

public class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;

    public TenantResolutionMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, VortexDbContext dbContext, ITenantContext tenantContext)
    {
        var path = context.Request.Path.Value ?? string.Empty;

        if (path.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/scalar", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/openapi", StringComparison.OrdinalIgnoreCase)
            || path.Equals("/api/v1/auth/login", StringComparison.OrdinalIgnoreCase)
            || path.Equals("/api/v1/auth/register", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/api/v1/health", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/api/v1/platform", StringComparison.OrdinalIgnoreCase)
            || path.Equals("/api/v1/tenants/public", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        var tenantIdClaim = context.User.FindFirst("tenant_id")?.Value;
        if (string.IsNullOrEmpty(tenantIdClaim) || !Guid.TryParse(tenantIdClaim, out var tenantId))
        {
            await WriteUnauthorized(context, "TENANT_NOT_RESOLVED", "Tenant could not be resolved from token.");
            return;
        }

        var tenant = await dbContext.Tenants
            .FirstOrDefaultAsync(t => t.Id == tenantId && t.IsActive);

        if (tenant is null)
        {
            await WriteUnauthorized(context, "TENANT_NOT_FOUND", "Tenant not found or inactive.");
            return;
        }

        tenantContext.SetTenant(tenant.Id, tenant.Slug, tenant.ConnectionString);

        await _next(context);
    }

    private static async Task WriteUnauthorized(HttpContext context, string errorCode, string message)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        context.Response.ContentType = "application/json";
        var response = ApiResponse<object>.Fail(errorCode, message);
        await context.Response.WriteAsync(JsonSerializer.Serialize(response));
    }
}
