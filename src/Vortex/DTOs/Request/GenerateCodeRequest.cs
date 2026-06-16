namespace Vortex.DTOs.Request;

public class GenerateCodeRequest
{
    public Guid    AccountId { get; set; }
    public decimal Amount    { get; set; }
    public string  Type      { get; set; } = default!; // "deposit" | "withdrawal"
}
