using Vortex.Enums;

namespace Vortex.Models;

public class User
{
    public Guid     Id           { get; set; }
    public string   Email        { get; set; } = "";
    public string   PasswordHash { get; set; } = "";
    public string   FirstName    { get; set; } = "";
    public string   LastName     { get; set; } = "";
    public UserRole Role         { get; set; } = UserRole.Client;
    public bool     IsActive     { get; set; } = true;
    public DateTime CreatedAt    { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt    { get; set; } = DateTime.UtcNow;

    public ICollection<Account> Accounts { get; set; } = new List<Account>();
}
