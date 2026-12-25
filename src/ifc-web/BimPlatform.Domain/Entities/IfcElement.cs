using BimPlatform.Domain.Common;
using BimPlatform.Domain.Enums;
using BimPlatform.Domain.ValueObjects;

namespace BimPlatform.Domain.Entities;

public class IfcElement : BaseEntity
{
    public Guid ModelId { get; private set; }
    public GlobalId GlobalId { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public IfcElementType ElementType { get; private set; }
    public string IfcType { get; private set; } = default!;
    public string? StoreyName { get; private set; }
    public ElementBoundingBox? BoundingBox { get; private set; }

    public IfcModel Model { get; private set; } = default!;

    private readonly List<PropertySet> _propertySets = new();
    public IReadOnlyCollection<PropertySet> PropertySets => _propertySets.AsReadOnly();

    private IfcElement() { }

    public IfcElement(
        Guid modelId,
        GlobalId globalId,
        string name,
        string? description,
        IfcElementType elementType,
        string ifcType,
        string? storeyName,
        ElementBoundingBox? boundingBox = null)
    {
        ModelId = modelId;
        GlobalId = globalId;
        Name = name;
        Description = description;
        ElementType = elementType;
        IfcType = ifcType;
        StoreyName = storeyName;
        BoundingBox = boundingBox;
    }
}
