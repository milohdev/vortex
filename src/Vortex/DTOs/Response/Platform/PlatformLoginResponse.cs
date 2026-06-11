namespace Vortex.DTOs.Response.Platform;

public class PlatformLoginResponse
{
    public string            Token     { get; set; } = string.Empty;
    public DateTime          ExpiresAt { get; set; }
    public PlatformAdminInfo Admin     { get; set; } = default!;
}

public class PlatformAdminInfo
{
    public Guid   Id        { get; set; }
    public string Email     { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName  { get; set; } = string.Empty;
}
