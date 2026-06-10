namespace Vortex.DTOs.Request;

public class ExchangeRateRequest
{
    public string  From { get; set; } = "";
    public string  To   { get; set; } = "";
    public decimal Rate { get; set; }
}
