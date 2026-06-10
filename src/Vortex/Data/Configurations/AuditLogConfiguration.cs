namespace Vortex.Data.Configurations;

// AuditLog lives in MongoDB, not in EF/PostgreSQL.
// MongoDB collection name used by AuditService (B3).
public static class AuditLogCollectionNames
{
    public const string AuditLogs = "audit_logs";
}
