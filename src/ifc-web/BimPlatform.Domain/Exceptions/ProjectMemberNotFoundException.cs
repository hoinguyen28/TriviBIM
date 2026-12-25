namespace BimPlatform.Domain.Exceptions;

public class ProjectMemberNotFoundException : NotFoundException
{
    public ProjectMemberNotFoundException(Guid userId) : base($"Member '{userId}' was not found.") { }
}
