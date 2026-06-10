using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Vortex.Models;

public class AuditLog
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid? UserId { get; set; }
    public string Action { get; set; } = default!;
    public string? EntityType { get; set; }
    public string? EntityId { get; set; }
    public string? Details { get; set; }
    public string? CorrelationId { get; set; }
    public DateTime CreatedAt { get; set; }
}