using BimPlatform.Domain.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace BimPlatform.Infrastructure.BackgroundJobs;

/// <summary>
/// Remembers in the storage the runs that stopped in the normal way while the database was away. When a machine goes
/// down, the database often ends before the server.
/// </summary>
public class StoppedRuns(IFileStorageService storage, ILogger<StoppedRuns> logger)
{
    private readonly string _folder = storage.GetAbsolutePath("stopped-runs");

    public void Remember(Guid runId)
    {
        try
        {
            // A folder in the empty place of the storage would hide that the storage is away.
            if (storage.IsAway()) return;
            Directory.CreateDirectory(_folder);
            File.WriteAllBytes(PathOf(runId), []);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "The stop could not be written down");
        }
    }

    public IReadOnlyList<Guid> GetAll()
        => Directory.Exists(_folder)
            ? Directory.GetFiles(_folder).Select(Path.GetFileName).Where(name => Guid.TryParse(name, out _)).Select(name => Guid.Parse(name!)).ToList()
            : [];

    public void Forget(Guid runId) => File.Delete(PathOf(runId));

    private string PathOf(Guid runId) => Path.Combine(_folder, runId.ToString("N"));
}
