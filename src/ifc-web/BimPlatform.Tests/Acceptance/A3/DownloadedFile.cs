namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>The answer to a download, with the decoded file name.</summary>
public sealed record DownloadedFile(string? Name, byte[] Content)
{
    // A comparison of whole files by the assertion library is slow and prints them.
    public bool Has(byte[] expected) => Content.AsSpan().SequenceEqual(expected);
}
