using Vortex.Enums;

namespace Vortex.DTOs.Request;

public class TransactionFilter
{
    public TransactionType? Type     { get; set; }
    public DateTime?        From     { get; set; }
    public DateTime?        To       { get; set; }
    public int              Page     { get; set; } = 1;
    public int              PageSize { get; set; } = 20;
}
