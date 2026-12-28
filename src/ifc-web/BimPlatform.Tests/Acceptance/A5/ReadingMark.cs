namespace BimPlatform.Tests.Acceptance.A5;

/// <summary>
/// A text for one element or property of a file. When the server stores it, the <see cref="ReadingGate"/> notes that
/// and, while the gate is closed, does what the kind says.
/// </summary>
internal sealed record ReadingMark(string Key, MarkKind Kind)
{
    public const string Prefix = "a5mark";

    /// <summary>The text for the file.</summary>
    public string Text => Key + Kind.ToString().ToLowerInvariant();
}
