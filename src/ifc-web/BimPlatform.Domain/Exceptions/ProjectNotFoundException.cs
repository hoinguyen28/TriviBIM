namespace BimPlatform.Domain.Exceptions;

public class ProjectNotFoundException : NotFoundException
{
    public ProjectNotFoundException(Guid id) : base($"Project '{id}' was not found.") { }
}
