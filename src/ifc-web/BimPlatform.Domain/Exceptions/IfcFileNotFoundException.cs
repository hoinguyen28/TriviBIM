namespace BimPlatform.Domain.Exceptions;

public class IfcFileNotFoundException : NotFoundException
{
    public IfcFileNotFoundException(Guid id) : base($"IFC file '{id}' was not found.") { }
}
