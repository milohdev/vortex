namespace Vortex.Models;

public class CrossTenantTransfer
{
    public Guid    Id                { get; set; }
    public Guid    SourceTenantId    { get; set; }
    public Guid    SourceAccountId   { get; set; }
    public Guid    DestTenantId      { get; set; }
    public string  DestAccountNumber { get; set; } = default!;
    public decimal Amount            { get; set; }
    public string  SourceCurrency    { get; set; } = default!;
    public string  DestCurrency      { get; set; } = default!;
    public decimal? ExchangeRate     { get; set; }
    public decimal? Commission       { get; set; }
    public string  Status            { get; set; } = "success";
    public string? Description       { get; set; }
    public DateTime CreatedAt        { get; set; }
}
