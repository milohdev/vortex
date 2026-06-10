using Npgsql;
using Vortex.Enums;

namespace Vortex.Data;

public static class NpgsqlEnumMappings
{
    public static NpgsqlDataSourceBuilder RegisterEnums(this NpgsqlDataSourceBuilder builder)
    {
        builder.MapEnum<Currency>("currency_type");
        builder.MapEnum<CommissionType>("commission_type");
        builder.MapEnum<UserRole>("user_role");
        builder.MapEnum<AccountStatus>("account_status");
        builder.MapEnum<TransactionType>("transaction_type");
        builder.MapEnum<TransactionStatus>("transaction_status");
        return builder;
    }
}
