using NpgsqlTypes;

namespace Vortex.Enums;

public enum AccountStatus
{
    [PgName("active")]   Active,
    [PgName("inactive")] Inactive,
    [PgName("blocked")]  Blocked
}
