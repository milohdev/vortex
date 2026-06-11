using Vortex.Enums;

namespace Vortex.DTOs.Response;

public class TenantConfigResponse
{
    public Guid     Id                  { get; set; }
    public string   Name                { get; set; } = "";
    public string   Slug                { get; set; } = "";
    public Currency MainCurrency        { get; set; }
    public decimal  MaxTransactionLimit { get; set; }
    public string   CommissionType      { get; set; } = "";
    public decimal  CommissionValue     { get; set; }
    public List<ExchangeRateResponse> ExchangeRates { get; set; } = new();
    public string?  WebhookUrl          { get; set; }
    public bool     IsActive            { get; set; }
}
