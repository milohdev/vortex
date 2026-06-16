using Vortex.Enums;

namespace Vortex.DTOs.Response;

public class CrossTenantTransferResponse : TransactionResponse
{
    public string DestTenantName    { get; set; } = "";
    public string DestAccountNumber { get; set; } = "";
}
