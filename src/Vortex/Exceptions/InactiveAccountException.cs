namespace Vortex.Exceptions;

public class InactiveAccountException : DomainException
{
    public InactiveAccountException(string message) : base(message) { }
}