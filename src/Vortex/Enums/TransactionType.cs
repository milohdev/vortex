using NpgsqlTypes;

namespace Vortex.Enums;

public enum TransactionType
{
    [PgName("deposit")]    Deposit,
    [PgName("withdrawal")] Withdrawal,
    [PgName("transfer")]   Transfer
}
