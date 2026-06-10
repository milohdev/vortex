namespace Vortex.DTOs.Response;

public class PagedTransactionsResponse
{
    public List<TransactionResponse> Data       { get; set; } = new();
    public int                       Page       { get; set; }
    public int                       PageSize   { get; set; }
    public int                       Total      { get; set; }
    public int                       TotalPages { get; set; }
}
