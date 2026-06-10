using Vortex.Interfaces;

namespace Vortex.Services;

public class TenantContext : ITenantContext
{
    public Guid   TenantId         { get; private set; }
    public string TenantSlug       { get; private set; } = "";
    public string ConnectionString { get; private set; } = "";
    public bool   IsResolved       { get; private set; }

    public void SetTenant(Guid id, string slug, string connectionString)
    {
        TenantId         = id;
        TenantSlug       = slug;
        ConnectionString = connectionString;
        IsResolved       = true;
    }
}
