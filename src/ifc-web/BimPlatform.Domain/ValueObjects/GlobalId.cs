using BimPlatform.Domain.Exceptions;

namespace BimPlatform.Domain.ValueObjects;

public record GlobalId
{
    public string Value { get; }

    public GlobalId(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length != 22)
            throw new DomainException($"Invalid IFC GlobalId: must be exactly 22 characters, got '{value}'.");
        Value = value;
    }

    public override string ToString() => Value;
}
