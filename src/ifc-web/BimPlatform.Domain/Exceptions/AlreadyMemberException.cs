namespace BimPlatform.Domain.Exceptions;

public class AlreadyMemberException : ConflictException
{
    public AlreadyMemberException() : base("The user is already a member of the project.") { }
}
