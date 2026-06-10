namespace Vortex.Models;

// POCO serialized as JSONB inside the tenants.exchange_rates column — not an EF entity.
public class ExchangeRate
{
    public string From { get; set; } = default!;
    public string To { get; set; } = default!;
    public decimal Rate { get; set; }
}