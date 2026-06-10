using NpgsqlTypes;

namespace Vortex.Enums;

public enum CommissionType
{
    [PgName("FIXED")]      Fixed,
    [PgName("PERCENTAGE")] Percentage
}
