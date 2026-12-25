namespace BimPlatform.Domain.Exceptions;

public class LastAdministratorException : ConflictException
{
    public LastAdministratorException() : base("At least one enabled administrator must remain.") { }
}
