namespace Vortex.Models;

public class PlatformAdmin
{
    public Guid     Id           { get; set; }
    public string   Email        { get; set; } = string.Empty;
    public string   PasswordHash { get; set; } = string.Empty;
    public string   FirstName    { get; set; } = string.Empty;
    public string   LastName     { get; set; } = string.Empty;
    public bool     IsActive     { get; set; } = true;
    public DateTime CreatedAt    { get; set; }
    public DateTime? UpdatedAt   { get; set; }
}
