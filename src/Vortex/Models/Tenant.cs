using Vortex.Enums;

namespace Vortex.Models;

public class Tenant
{
    public Guid Id { get; set; }
    public string Name { get; set; } = default!;
    public string Slug { get; set; } = default!;
    public string ConnectionString { get; set; } = default!;
    public CurrencyType MainCurrency { get; set; }
    public decimal MaxTransactionLimit { get; set; }
    public CommissionType CommissionType { get; set; }
    public decimal CommissionValue { get; set; }
    public List<ExchangeRate> ExchangeRates { get; set; } = new();
    public string? WebhookUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}