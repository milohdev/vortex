namespace Vortex.Data.Configurations;

// ExchangeRate is not an EF entity — it's a POCO serialized as JSONB inside tenants.exchange_rates.
// Configuration lives in TenantConfiguration via HasColumnType("jsonb") + HasConversion.
public static class ExchangeRateConfiguration { }
