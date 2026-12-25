namespace BimPlatform.Domain.Exceptions;

public class ProjectNotFoundException : DomainException
{
    public ProjectNotFoundException(Guid id) : base($"Project '{id}' was not found.") { }
}

public class IfcFileNotFoundException : DomainException
{
    public IfcFileNotFoundException(Guid id) : base($"IFC file '{id}' was not found.") { }
}

public class IfcModelNotFoundException : DomainException
{
    public IfcModelNotFoundException(Guid ifcFileId) : base($"IFC model for file '{ifcFileId}' was not found.") { }
}

public class IfcElementNotFoundException : DomainException
{
    public IfcElementNotFoundException(Guid id) : base($"IFC element '{id}' was not found.") { }
}

public class InvalidIfcFileException : DomainException
{
    public InvalidIfcFileException(string message) : base(message) { }
}
