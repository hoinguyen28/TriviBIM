namespace BimPlatform.Domain.Exceptions;

public class ModelNotFoundException : NotFoundException
{
    public ModelNotFoundException(Guid id) : base($"Model '{id}' was not found.") { }
}
