namespace Vortex.Models;

public class ExchangeRate
{
    public string From { get; set; } = default!;
    public string To { get; set; } = default!;
    public decimal Rate { get; set; }
}