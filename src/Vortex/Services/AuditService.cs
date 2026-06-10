using Vortex.Interfaces;

namespace Vortex.Services;

public class AuditService : IAuditService
{
    public Task LogAsync(string tenantId, string action, string entityType,
        string? entityId = null, string? userId = null,
        string? correlationId = null, object? payload = null)
        => throw new NotImplementedException();
}
