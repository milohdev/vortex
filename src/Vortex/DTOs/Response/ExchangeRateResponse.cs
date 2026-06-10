namespace Vortex.DTOs.Response;

public class ExchangeRateResponse
{
    public string  From { get; set; } = "";
    public string  To   { get; set; } = "";
    public decimal Rate { get; set; }
}
