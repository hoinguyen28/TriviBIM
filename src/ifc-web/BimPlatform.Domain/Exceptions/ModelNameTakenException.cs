namespace BimPlatform.Domain.Exceptions;

public class ModelNameTakenException : ConflictException
{
    public ModelNameTakenException() : base("The project already has a model with this name.") { }
}
