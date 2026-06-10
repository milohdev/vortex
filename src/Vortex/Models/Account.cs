using Vortex.Enums;

namespace Vortex.Models;

public class Account
{
    public Guid          Id            { get; set; }
    public Guid          UserId        { get; set; }
    public string        AccountNumber { get; set; } = "";
    public Currency      Currency      { get; set; } = Currency.COP;
    public decimal       Balance       { get; set; }
    public AccountStatus Status        { get; set; } = AccountStatus.Active;
    public DateTime      CreatedAt     { get; set; } = DateTime.UtcNow;
    public DateTime      UpdatedAt     { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;
}
