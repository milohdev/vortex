namespace Vortex.Interfaces;

public interface IAuditService
{
    Task LogAsync(string tenantId, string action, string entityType,
        string? entityId = null, string? userId = null,
        string? correlationId = null, object? payload = null);
}
