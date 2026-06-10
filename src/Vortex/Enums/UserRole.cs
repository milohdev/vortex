using NpgsqlTypes;

namespace Vortex.Enums;

public enum UserRole
{
    [PgName("admin")]  Administrador,
    [PgName("client")] Cliente
}
