using System.Diagnostics;
using BimPlatform.Tests.Support;
using Xunit.Sdk;

namespace BimPlatform.Tests.Acceptance;

/// <summary>
/// The files of a server at one moment, to find what a request leaves behind. Files that go meanwhile are no
/// difference: a deletion of an earlier test may still be at work.
/// </summary>
internal sealed class StoredFiles
{
    private static readonly TimeSpan CleaningLimit = TimeSpan.FromSeconds(10);

    // Libraries keep small files of their own among the temporary files; the uploads of the tests are larger.
    private const long SmallTemporaryFile = 64 * 1024;

    private readonly TestApp _app;
    private readonly HashSet<string> _before;

    private StoredFiles(TestApp app)
    {
        _app = app;
        _before = [.. List(app)];
    }

    public static StoredFiles Remember(TestApp app) => new(app);

    public IReadOnlyList<string> New => List(_app).Where(f => !_before.Contains(f)).ToList();

    /// <summary>Files next to or above the storage folder.</summary>
    public static IReadOnlyList<string> OutsideStorage(TestApp app) =>
        List(app).Where(f => !IsBelow(app.StoragePath, f) && !IsBelow(app.TempPath, f)).ToList();

    public async Task ExpectNothingNewAsync(string purpose, TimeSpan? limit = null)
    {
        var time = Stopwatch.StartNew();
        while (New.Count > 0)
        {
            if (time.Elapsed > (limit ?? CleaningLimit))
                throw new XunitException($"No file may stay behind ({purpose}), but these did:\n{string.Join("\n", New)}");
            await Task.Delay(20);
        }
    }

    private static IEnumerable<string> List(TestApp app)
    {
        var root = new DirectoryInfo(app.StorageRoot);
        return root.Exists
            ? root.EnumerateFiles("*", SearchOption.AllDirectories)
                .Where(f => !IsBelow(app.TempPath, f.FullName) || SizeOf(f) >= SmallTemporaryFile).Select(f => f.FullName)
            : [];
    }

    private static bool IsBelow(string folder, string file) => file.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    private static long SizeOf(FileInfo file)
    {
        file.Refresh();
        return file.Exists ? file.Length : 0;
    }
}
