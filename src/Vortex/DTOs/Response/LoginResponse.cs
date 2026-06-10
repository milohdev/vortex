namespace Vortex.DTOs.Response;

public class LoginResponse
{
    public string Token { get; set; } = default!;
    public DateTime ExpiresAt { get; set; }
    public LoginUserInfo User { get; set; } = default!;
    public LoginTenantInfo Tenant { get; set; } = default!;
}

public class LoginUserInfo
{
    public Guid Id { get; set; }
    public string Email { get; set; } = default!;
    public string FirstName { get; set; } = default!;
    public string LastName { get; set; } = default!;
    public string Role { get; set; } = default!;
}

public class LoginTenantInfo
{
    public string Name { get; set; } = default!;
    public string Slug { get; set; } = default!;
}
