using Microsoft.EntityFrameworkCore;
using Vortex.Data;
using Vortex.DTOs.Response;
using Vortex.Interfaces;

namespace Vortex.Middlewares;

public class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;

    public TenantResolutionMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, VortexDbContext db, ITenantContext tenantContext)
    {
        var tenantClaim = context.User.FindFirst("tenant_id");
        if (tenantClaim != null && Guid.TryParse(tenantClaim.Value, out var tenantId))
        {
            var tenant = await db.Tenants
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == tenantId && t.IsActive);

            if (tenant is null)
            {
                context.Response.StatusCode  = 401;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(
                    ApiResponse<object>.Fail("TENANT_NOT_FOUND", "Tenant not found or inactive."));
                return;
            }

            tenantContext.SetTenant(tenant.Id, tenant.Slug, tenant.ConnectionString);
        }

        await _next(context);
    }
}
