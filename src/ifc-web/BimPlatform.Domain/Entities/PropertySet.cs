using BimPlatform.Domain.Common;

namespace BimPlatform.Domain.Entities;

public class PropertySet : BaseEntity
{
    public Guid ElementId { get; private set; }
    public string SetName { get; private set; } = default!;
    public string PropertyName { get; private set; } = default!;
    public string? Value { get; private set; }
    public string? Unit { get; private set; }
    public string DataType { get; private set; } = default!;

    public IfcElement Element { get; private set; } = default!;

    private PropertySet() { }

    public PropertySet(Guid elementId, string setName, string propertyName, string? value, string? unit, string dataType)
    {
        ElementId = elementId;
        SetName = setName;
        PropertyName = propertyName;
        Value = value;
        Unit = unit;
        DataType = dataType;
    }
}
