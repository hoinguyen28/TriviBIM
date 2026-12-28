namespace BimPlatform.Domain.Exceptions;

public class SameContentException : ConflictException
{
    public SameContentException(int number) : base($"The file is the same as version {number}, the newest one.") { }
}
