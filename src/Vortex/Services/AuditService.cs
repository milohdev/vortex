using System.Text.Json;
using MongoDB.Driver;
using Vortex.Interfaces;
using Vortex.Models;

namespace Vortex.Services;

public class AuditService : IAuditService
{
    private readonly IMongoCollection<AuditLog> _collection;
    private readonly ILogger<AuditService>      _logger;

    public AuditService(IMongoDatabase database, ILogger<AuditService> logger)
    {
        _collection = database.GetCollection<AuditLog>("audit_logs");
        _logger     = logger;
    }

    public async Task LogAsync(
        string  tenantId,
        string  action,
        string  entityType,
        string? entityId      = null,
        string? userId        = null,
        string? correlationId = null,
        object? payload       = null)
    {
        var log = new AuditLog
        {
            Id            = Guid.NewGuid(),
            TenantId      = Guid.TryParse(tenantId, out var tid) ? tid : Guid.Empty,
            UserId        = userId is not null && Guid.TryParse(userId, out var uid) ? uid : null,
            Action        = action,
            EntityType    = entityType,
            EntityId      = entityId,
            CorrelationId = correlationId,
            Details       = payload is not null ? JsonSerializer.Serialize(payload) : null,
            CreatedAt     = DateTime.UtcNow
        };

        try
        {
            await _collection.InsertOneAsync(log);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "AuditLog insert failed for action {Action}", action);
        }
    }
}
