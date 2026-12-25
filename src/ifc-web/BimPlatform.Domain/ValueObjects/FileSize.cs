using BimPlatform.Domain.Exceptions;

namespace BimPlatform.Domain.ValueObjects;

public record FileSize
{
    public long Value { get; }

    public FileSize(long bytes)
    {
        if (bytes < 0)
            throw new DomainException("File size cannot be negative.");
        Value = bytes;
    }

    public string ToHumanReadable() => Value switch
    {
        < 1024 => $"{Value} B",
        < 1_048_576 => $"{Value / 1024.0:F1} KB",
        < 1_073_741_824 => $"{Value / 1_048_576.0:F1} MB",
        _ => $"{Value / 1_073_741_824.0:F1} GB"
    };

    public override string ToString() => ToHumanReadable();
}
