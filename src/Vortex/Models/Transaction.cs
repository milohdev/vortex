using Vortex.Enums;

namespace Vortex.Models;

public class Transaction
{
    public Guid Id { get; set; }
    public TransactionType Type { get; set; }
    public TransactionStatus Status { get; set; }
    public decimal OriginalAmount { get; set; }
    public Currency OriginalCurrency { get; set; }
    public decimal ConvertedAmount { get; set; }
    public Currency DestCurrency { get; set; }
    public decimal ExchangeRate { get; set; }
    public decimal Commission { get; set; }
    public Guid? SourceAccountId { get; set; }
    public Guid? DestAccountId { get; set; }
    public string? Description    { get; set; }
    public string? IdempotencyKey { get; set; }
    public string? CorrelationId { get; set; }
    public DateTime CreatedAt { get; set; }

    public Account? SourceAccount { get; set; }
    public Account? DestAccount { get; set; }
}