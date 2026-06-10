using Vortex.Interfaces;

namespace Vortex.Services;

public class TenantContext : ITenantContext
{
    public Guid TenantId { get; private set; }
    public string TenantSlug { get; private set; } = string.Empty;
    public string ConnectionString { get; private set; } = string.Empty;
    public bool IsResolved { get; private set; }

    public void SetTenant(Guid tenantId, string slug, string connectionString)
    {
        TenantId = tenantId;
        TenantSlug = slug;
        ConnectionString = connectionString;
        IsResolved = true;
    }
}
