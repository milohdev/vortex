using Vortex.Enums;

namespace Vortex.DTOs.Request;

public class CreateAccountRequest
{
    public Guid         UserId   { get; set; }
    public CurrencyType Currency { get; set; } = CurrencyType.COP;
}
