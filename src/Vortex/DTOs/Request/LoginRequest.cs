namespace Vortex.DTOs.Request;

public class LoginRequest
{
    public string Email      { get; set; } = "";
    public string Password   { get; set; } = "";
    public string TenantSlug { get; set; } = "";
}
