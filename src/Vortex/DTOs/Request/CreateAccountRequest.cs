using Vortex.Enums;

namespace Vortex.DTOs.Request;

public class CreateAccountRequest
{
    public Currency Currency { get; set; } = Currency.COP;
}
