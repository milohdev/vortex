using Vortex.Enums;

namespace Vortex.Models;

public class Account
{
    public Guid         Id            { get; set; }
    public Guid         UserId        { get; set; }
    public string       AccountNumber { get; set; } = "";
    public CurrencyType Currency      { get; set; }
    public decimal      Balance       { get; set; }
    public AccountStatus Status       { get; set; } = AccountStatus.Active;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public User User { get; set; } = default!;
    public ICollection<Transaction> SourceTransactions { get; set; } = new List<Transaction>();
    public ICollection<Transaction> DestTransactions { get; set; } = new List<Transaction>();
}