namespace BimPlatform.Tests.Acceptance.A5;

/// <summary>One property as the server answers it, together with the name of its set.</summary>
internal sealed record ReadProperty(string Set, string Name, string? Value, string? Unit, string DataType);
