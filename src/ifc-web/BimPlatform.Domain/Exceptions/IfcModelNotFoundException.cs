namespace BimPlatform.Domain.Exceptions;

public class IfcModelNotFoundException : NotFoundException
{
    public IfcModelNotFoundException(Guid ifcFileId) : base($"IFC model for file '{ifcFileId}' was not found.") { }
}
