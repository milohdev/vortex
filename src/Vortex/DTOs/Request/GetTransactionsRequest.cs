using Vortex.Enums;

namespace Vortex.DTOs.Request;

public class GetTransactionsRequest
{
    public TransactionType? Type     { get; set; }
    public DateTime?        DateFrom { get; set; }
    public DateTime?        DateTo   { get; set; }
    public int              Page     { get; set; } = 1;
    public int              PageSize { get; set; } = 20;
}
