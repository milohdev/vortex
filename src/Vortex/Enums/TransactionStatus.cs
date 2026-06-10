using NpgsqlTypes;

namespace Vortex.Enums;

public enum TransactionStatus
{
    [PgName("success")] Success,
    [PgName("failed")]  Failed
}
