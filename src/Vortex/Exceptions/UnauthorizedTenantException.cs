namespace Vortex.Exceptions;

public class UnauthorizedTenantException : DomainException
{
    public UnauthorizedTenantException(string message) : base(message) { }
}
