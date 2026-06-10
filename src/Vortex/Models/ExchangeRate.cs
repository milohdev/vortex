namespace Vortex.Models;

// POCO serialized as JSONB inside the tenants.exchange_rates column — not an EF entity.
public class ExchangeRate
{
    public string From { get; set; } = "";
    public string To   { get; set; } = "";
    public decimal Rate { get; set; }
}
