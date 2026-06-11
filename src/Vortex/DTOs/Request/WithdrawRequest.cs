namespace Vortex.DTOs.Request;

public class WithdrawRequest
{
    public decimal Amount      { get; set; }
    public string? Description { get; set; }
}
