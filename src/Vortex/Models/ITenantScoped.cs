namespace Vortex.Models;

public interface ITenantScoped
{
    Guid TenantId { get; }
}
