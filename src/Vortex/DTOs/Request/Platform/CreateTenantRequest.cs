using Vortex.DTOs.Request;

namespace Vortex.DTOs.Request.Platform;

public class CreateTenantRequest
{
    public string                    Name                { get; set; } = string.Empty;
    public string                    Slug                { get; set; } = string.Empty;
    public string                    MainCurrency        { get; set; } = string.Empty;
    public decimal                   MaxTransactionLimit { get; set; }
    public string                    CommissionType      { get; set; } = string.Empty;
    public decimal                   CommissionValue     { get; set; }
    public List<ExchangeRateRequest>? ExchangeRates      { get; set; }
    public string                    AdminEmail          { get; set; } = string.Empty;
    public string                    AdminPassword       { get; set; } = string.Empty;
    public string                    AdminFirstName      { get; set; } = string.Empty;
    public string                    AdminLastName       { get; set; } = string.Empty;
    public string                    AdminDocumentNumber { get; set; } = string.Empty;
}
