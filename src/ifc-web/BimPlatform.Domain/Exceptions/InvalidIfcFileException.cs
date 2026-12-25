namespace BimPlatform.Domain.Exceptions;

public class InvalidIfcFileException : DomainException
{
    public InvalidIfcFileException(string message) : base(message) { }
}
