namespace Vortex.DTOs.Response;

public class CorrespondentCodeResponse
{
    public string   Pin       { get; set; } = default!;
    public decimal  Amount    { get; set; }
    public string   Type      { get; set; } = default!;
    public DateTime ExpiresAt { get; set; }
}
