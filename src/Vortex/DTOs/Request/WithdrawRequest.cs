namespace Vortex.DTOs.Request;

public class WithdrawRequest
{
    public Guid    AccountId   { get; set; }
    public decimal Amount      { get; set; }
    public string? Description { get; set; }
}
