using BimPlatform.Domain.Interfaces.Repositories;
using BimPlatform.Domain.Interfaces.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BimPlatform.Infrastructure.BackgroundJobs;

/// <summary>Deletes the files that <see cref="IUnusedFileRepository"/> releases, and nothing else.</summary>
public sealed class UnusedFileCleanupService(
    IServiceScopeFactory scopes, IFileStorageService storage, ILogger<UnusedFileCleanupService> logger)
    : BackgroundService, IUnusedFileCleanup
{
    // On Windows a file cannot be deleted while the parser reads it.
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan IdleDelay = TimeSpan.FromMinutes(1);

    private readonly SemaphoreSlim _requests = new(0);

    public void Request() => _requests.Release();

    /// <summary>Runs before the server takes requests, so every reserved file belongs to an upload that never ended.</summary>
    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        using (var scope = scopes.CreateScope())
            await scope.ServiceProvider.GetRequiredService<IUnusedFileRepository>().ReleaseAllAsync(cancellationToken);
        await base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = IdleDelay;
            try
            {
                if (!await DeleteReleasedAsync(stoppingToken)) delay = RetryDelay;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Deleting unused files failed; it is tried again later.");
            }
            await _requests.WaitAsync(delay, stoppingToken);
        }
    }

    public override void Dispose()
    {
        _requests.Dispose();
        base.Dispose();
    }

    private async Task<bool> DeleteReleasedAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var files = scope.ServiceProvider.GetRequiredService<IUnusedFileRepository>();
        var isComplete = true;
        foreach (var path in await files.GetReleasedAsync(ct))
        {
            if (TryDelete(path)) await files.RemoveAsync(path, ct);
            else isComplete = false;
        }
        return isComplete;
    }

    private bool TryDelete(string path)
    {
        try
        {
            storage.Delete(path);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogDebug(ex, "{Path} is still in use.", path);
            return false;
        }
    }
}
