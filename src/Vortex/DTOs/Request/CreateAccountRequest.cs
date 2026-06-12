using Vortex.Enums;

namespace Vortex.DTOs.Request;

public class CreateAccountRequest
{
    public string   DocumentNumber { get; set; } = default!;
    public Currency Currency       { get; set; } = Currency.COP;
}
