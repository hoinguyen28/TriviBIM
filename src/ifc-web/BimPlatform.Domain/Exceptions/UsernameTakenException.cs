namespace BimPlatform.Domain.Exceptions;

public class UsernameTakenException : ConflictException
{
    public UsernameTakenException() : base("The user name is already in use.") { }
}
