namespace BimPlatform.Domain.Exceptions;

public class IfcElementNotFoundException : NotFoundException
{
    public IfcElementNotFoundException(Guid id) : base($"IFC element '{id}' was not found.") { }
}
