using Vortex.Enums;

namespace Vortex.DTOs.Response;

public class AccountResponse
{
    public Guid     Id            { get; set; }
    public Guid     UserId        { get; set; }
    public string?  HolderName    { get; set; }
    public string   AccountNumber { get; set; } = "";
    public Currency Currency      { get; set; }
    public decimal  Balance       { get; set; }
    public string   Status        { get; set; } = "";
    public DateTime CreatedAt     { get; set; }
}
