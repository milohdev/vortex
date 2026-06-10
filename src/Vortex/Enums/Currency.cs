using NpgsqlTypes;

namespace Vortex.Enums;

public enum Currency
{
    [PgName("COP")] COP,
    [PgName("USD")] USD,
    [PgName("EUR")] EUR
}
