using Vortex.Enums;

namespace Vortex.DTOs.Request;

public class CreateAccountRequest
{
    public Guid?    UserId         { get; set; }
    public string?  DocumentNumber { get; set; }
    public Currency Currency       { get; set; } = Currency.COP;
}
