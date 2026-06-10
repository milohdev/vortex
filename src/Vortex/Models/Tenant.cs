using Vortex.Enums;

namespace Vortex.Models;

public class Tenant
{
    public Guid   Id                   { get; set; }
    public string Name                 { get; set; } = "";
    public string Slug                 { get; set; } = "";
    public Currency      MainCurrency         { get; set; } = Currency.COP;
    public decimal       MaxTransactionLimit  { get; set; } = 999_999_999m;
    public CommissionType CommissionType      { get; set; } = CommissionType.Fixed;
    public decimal       CommissionValue      { get; set; }
    public List<ExchangeRate> ExchangeRates   { get; set; } = new();
    public string? WebhookUrl          { get; set; }
    public string  ConnectionString    { get; set; } = "";
    public bool    IsActive            { get; set; } = true;
    public DateTime CreatedAt          { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt          { get; set; } = DateTime.UtcNow;
}
