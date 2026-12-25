namespace BimPlatform.Domain.Exceptions;

public class UserAccountNotFoundException : NotFoundException
{
    public UserAccountNotFoundException(Guid id) : base($"User '{id}' was not found.") { }
}
