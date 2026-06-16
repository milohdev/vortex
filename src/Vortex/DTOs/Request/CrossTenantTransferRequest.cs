namespace Vortex.DTOs.Request;

public class CrossTenantTransferRequest
{
    public Guid    SourceAccountId    { get; set; }
    public string  DestTenantSlug     { get; set; } = default!;
    public string  DestAccountNumber  { get; set; } = default!;
    public decimal Amount             { get; set; }
    public string? Description        { get; set; }
}
