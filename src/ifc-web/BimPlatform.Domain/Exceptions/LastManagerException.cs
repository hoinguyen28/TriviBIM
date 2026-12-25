namespace BimPlatform.Domain.Exceptions;

public class LastManagerException : ConflictException
{
    public LastManagerException() : base("At least one manager must remain in the project.") { }
}
