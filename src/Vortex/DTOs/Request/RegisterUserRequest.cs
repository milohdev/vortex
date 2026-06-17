using Vortex.Enums;

namespace Vortex.DTOs.Request;

public class RegisterRequest
{
    public string? Slug { get; set; }         // requerido en registro público; null en flujo admin
    public string Email { get; set; } = default!;
    public string Password { get; set; } = default!;
    public string FirstName { get; set; } = default!;
    public string LastName { get; set; } = default!;
    public UserRole Role { get; set; }
    public string DocumentNumber { get; set; } = string.Empty;
}
