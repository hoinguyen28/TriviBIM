namespace BimPlatform.Domain.Exceptions;

public class AccessTokenNotFoundException : NotFoundException
{
    public AccessTokenNotFoundException(Guid id) : base($"Token '{id}' was not found.") { }
}
