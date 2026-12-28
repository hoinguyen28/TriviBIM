using BimPlatform.Application.ModelVersions.Commands.ParseModelVersion;
using BimPlatform.Domain.Interfaces.Services;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BimPlatform.Infrastructure.BackgroundJobs;

public class IfcParsingBackgroundService(
    IIfcParsingQueue queue, IServiceScopeFactory scopes, ILogger<IfcParsingBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var versionId in queue.DequeueAllAsync(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<IMediator>().Send(new ParseModelVersionCommand(versionId), stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Reading version {VersionId} ended without a result", versionId);
            }
        }
    }
}
