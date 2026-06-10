using Vortex.Enums;

namespace Vortex.DTOs.Request;

public class UpdateTenantConfigRequest
{
    public decimal?        MaxTransactionLimit { get; set; }
    public CommissionType? CommissionType      { get; set; }
    public decimal?        CommissionValue     { get; set; }
    public string?         WebhookUrl          { get; set; }
}
