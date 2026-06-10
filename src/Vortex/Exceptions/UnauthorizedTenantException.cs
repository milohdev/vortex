namespace Vortex.Exceptions;

public class UnauthorizedTenantException : DomainException
{
    public UnauthorizedTenantException() : base("Access denied: resource belongs to a different tenant.") { }
    public UnauthorizedTenantException(string message) : base(message) { }
}
