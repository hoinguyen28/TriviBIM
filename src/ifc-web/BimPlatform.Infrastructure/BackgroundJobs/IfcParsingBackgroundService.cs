using BimPlatform.Application.ModelVersions.Commands.ParseModelVersion;
using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Interfaces.Repositories;
using BimPlatform.Domain.Interfaces.Services;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BimPlatform.Infrastructure.BackgroundJobs;

/// <summary>Reads the waiting versions one after the other. What waits is only in the database.</summary>
public sealed class IfcParsingBackgroundService(
    IServiceScopeFactory scopes, StoppedRuns stoppedRuns, IHostApplicationLifetime lifetime, ILogger<IfcParsingBackgroundService> logger)
    : BackgroundService, IIfcParsingQueue
{
    private static readonly TimeSpan IdleDelay = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan OutageDelay = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan ReleaseTimeout = TimeSpan.FromSeconds(5);

    private readonly SemaphoreSlim _requests = new(0);
    private readonly Guid _runId = Guid.NewGuid();

    public void Notify() => _requests.Release();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // The server stops its services only after the open downloads, and by then its time can be over.
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, lifetime.ApplicationStopping);
        var ct = stopping.Token;
        try
        {
            while (!ct.IsCancellationRequested)
            {
                if (!await TryReadNextAsync(ct)) await _requests.WaitAsync(IdleDelay, ct);
            }
        }
        catch (Exception) when (ct.IsCancellationRequested)
        {
        }
        if (!await TryReleaseAsync()) stoppedRuns.Remember(_runId);
    }

    public override void Dispose()
    {
        _requests.Dispose();
        base.Dispose();
    }

    /// <summary>Returns false when nothing waits.</summary>
    private async Task<bool> TryReadNextAsync(CancellationToken ct)
    {
        ParseJob? job = null;
        try
        {
            await ReleaseStoppedRunsAsync(ct);
            using var scope = scopes.CreateScope();
            job = await scope.ServiceProvider.GetRequiredService<IParseJobRepository>().TakeNextAsync(_runId, ct);
            if (job is null) return false;
            await scope.ServiceProvider.GetRequiredService<IMediator>().Send(new ParseModelVersionCommand(job), ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "Reading version {VersionId} is tried again", job?.VersionId);
            // A kill while the server only waits is no failed try either.
            await TryReleaseAsync();
            await Task.Delay(OutageDelay, ct);
        }
        return true;
    }

    private async Task ReleaseStoppedRunsAsync(CancellationToken ct)
    {
        foreach (var runId in stoppedRuns.GetAll())
        {
            using var scope = scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IParseJobRepository>().ReleaseAsync(runId, ct);
            stoppedRuns.Forget(runId);
        }
    }

    /// <summary>Takes back that this run has begun to read a version: a normal stop is no failed try.</summary>
    private async Task<bool> TryReleaseAsync()
    {
        try
        {
            using var timeout = new CancellationTokenSource(ReleaseTimeout);
            using var scope = scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IParseJobRepository>().ReleaseAsync(_runId, timeout.Token);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "The interrupted reading could not be given back");
            return false;
        }
    }
}
