namespace Vortex.Interfaces;

public interface ITenantContext
{
    Guid TenantId { get; }
    string TenantSlug { get; }
    string ConnectionString { get; }
    bool IsResolved { get; }
    void SetTenant(Guid tenantId, string slug, string connectionString);
}
