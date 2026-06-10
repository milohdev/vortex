namespace Vortex.Exceptions;

public class InsufficientFundsException : DomainException
{
    public InsufficientFundsException() : base("Insufficient funds for this operation.") { }
    public InsufficientFundsException(string message) : base(message) { }
}
