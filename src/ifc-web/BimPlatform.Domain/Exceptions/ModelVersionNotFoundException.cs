namespace BimPlatform.Domain.Exceptions;

public class ModelVersionNotFoundException : NotFoundException
{
    public ModelVersionNotFoundException(Guid id) : base($"Version '{id}' was not found.") { }
}
