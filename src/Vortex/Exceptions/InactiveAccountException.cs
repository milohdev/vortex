namespace Vortex.Exceptions;

public class InactiveAccountException : DomainException
{
    public InactiveAccountException() : base("Account is inactive or blocked.") { }
    public InactiveAccountException(string message) : base(message) { }
}
