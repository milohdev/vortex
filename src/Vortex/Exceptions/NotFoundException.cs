namespace Vortex.Exceptions;

public class NotFoundException : DomainException
{
    public NotFoundException(string message) : base(message) { }
    public NotFoundException(string entity, object id) : base($"{entity} with id '{id}' was not found.") { }
}
