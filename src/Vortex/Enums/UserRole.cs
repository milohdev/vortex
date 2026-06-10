using NpgsqlTypes;

namespace Vortex.Enums;

public enum UserRole
{
    [PgName("admin")]  Admin,
    [PgName("client")] Client
}
