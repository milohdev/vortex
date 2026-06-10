using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Vortex.Models;

public class AuditLog
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string?  Id            { get; set; }
    public string   TenantId      { get; set; } = "";
    public string   Action        { get; set; } = "";
    public string   EntityType    { get; set; } = "";
    public string?  EntityId      { get; set; }
    public string?  UserId        { get; set; }
    public string?  CorrelationId { get; set; }
    public object?  Payload       { get; set; }
    public DateTime CreatedAt     { get; set; } = DateTime.UtcNow;
}
