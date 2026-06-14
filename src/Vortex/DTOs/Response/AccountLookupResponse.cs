namespace Vortex.DTOs.Response;

public class AccountLookupResponse
{
    public Guid   Id            { get; set; }
    public string AccountNumber { get; set; } = string.Empty;
    public string Currency      { get; set; } = string.Empty;
    public string HolderName   { get; set; } = string.Empty;
    public string Status        { get; set; } = string.Empty;
}
