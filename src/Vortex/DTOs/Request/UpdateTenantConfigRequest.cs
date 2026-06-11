namespace Vortex.DTOs.Request;

public class UpdateTenantConfigRequest
{
    public decimal?                   MaxTransactionLimit { get; set; }
    public string?                    CommissionType      { get; set; }
    public decimal?                   CommissionValue     { get; set; }
    public List<ExchangeRateRequest>? ExchangeRates       { get; set; }
    public string?                    WebhookUrl          { get; set; }
}
