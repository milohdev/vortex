namespace Vortex.DTOs.Request;

public class LoginRequest
{
    public string Slug { get; set; } = default!;
    public string Email { get; set; } = default!;
    public string Password { get; set; } = default!;
}
