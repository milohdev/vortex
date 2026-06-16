namespace Vortex.Models;

public class CorrespondentCode
{
    public Guid     Id        { get; set; }
    public string   Pin       { get; set; } = default!;
    public Guid     UserId    { get; set; }
    public Guid     AccountId { get; set; }
    public decimal  Amount    { get; set; }
    public string   Type      { get; set; } = default!; // "deposit" | "withdrawal"
    public bool     IsUsed    { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public User?    User      { get; set; }
    public Account? Account   { get; set; }
}
