namespace Vortex.DTOs.Response;

public class CodeDetailsResponse
{
    public string   Pin           { get; set; } = default!;
    public string   ClientName    { get; set; } = default!;
    public string   AccountNumber { get; set; } = default!;
    public decimal  Amount        { get; set; }
    public string   Type          { get; set; } = default!;
    public DateTime ExpiresAt     { get; set; }
}
