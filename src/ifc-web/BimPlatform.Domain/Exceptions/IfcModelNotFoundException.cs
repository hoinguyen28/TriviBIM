namespace BimPlatform.Domain.Exceptions;

public class IfcModelNotFoundException : NotFoundException
{
    public IfcModelNotFoundException(Guid versionId) : base($"There is no content of a version '{versionId}'.") { }
}
