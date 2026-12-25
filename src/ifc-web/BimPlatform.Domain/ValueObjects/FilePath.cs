using BimPlatform.Domain.Exceptions;

namespace BimPlatform.Domain.ValueObjects;

public record FilePath
{
    public string Value { get; }

    public FilePath(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("File path cannot be empty.");
        Value = value;
    }

    public override string ToString() => Value;
}
