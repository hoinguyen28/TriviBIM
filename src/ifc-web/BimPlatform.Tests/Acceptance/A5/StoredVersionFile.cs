using BimPlatform.Tests.Support;
using Xunit.Sdk;

namespace BimPlatform.Tests.Acceptance.A5;

internal static class StoredVersionFile
{
    /// <summary>The stored file with exactly this content, wherever the server keeps it.</summary>
    public static string PathOf(TestApp app, byte[] content) =>
        Directory.EnumerateFiles(app.StoragePath, "*", SearchOption.AllDirectories)
            .SingleOrDefault(f => new FileInfo(f).Length == content.Length && File.ReadAllBytes(f).AsSpan().SequenceEqual(content))
        ?? throw new XunitException("Setup: no stored file has the content of the version.");
}
