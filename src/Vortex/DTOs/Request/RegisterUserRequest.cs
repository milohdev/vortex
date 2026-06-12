using Vortex.Enums;

namespace Vortex.DTOs.Request;

public class RegisterRequest
{
    public string Email { get; set; } = default!;
    public string Password { get; set; } = default!;
    public string FirstName { get; set; } = default!;
    public string LastName { get; set; } = default!;
    public UserRole Role { get; set; }
    public string DocumentNumber { get; set; } = string.Empty;
}
