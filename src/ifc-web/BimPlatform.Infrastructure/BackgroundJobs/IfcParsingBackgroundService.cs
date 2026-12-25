using BimPlatform.Application.IfcFiles.Commands.ParseIfcFile;
using BimPlatform.Domain.Interfaces.Repositories;
using BimPlatform.Domain.Interfaces.Services;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BimPlatform.Infrastructure.BackgroundJobs;

public class IfcParsingBackgroundService : BackgroundService
{
    private readonly IIfcParsingQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<IfcParsingBackgroundService> _logger;

    public IfcParsingBackgroundService(
        IIfcParsingQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<IfcParsingBackgroundService> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("IFC parsing background service started.");

        await foreach (var ifcFileId in _queue.DequeueAllAsync(stoppingToken))
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                await mediator.Send(new ParseIfcFileCommand(ifcFileId), stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Unhandled error while parsing IFC file {FileId}", ifcFileId);
                try
                {
                    using var scope2 = _scopeFactory.CreateScope();
                    var repo = scope2.ServiceProvider.GetRequiredService<IIfcFileRepository>();
                    var ifcFile = await repo.GetByIdAsync(ifcFileId, stoppingToken);
                    if (ifcFile is not null && ifcFile.Status != Domain.Enums.IfcFileStatus.Failed)
                    {
                        ifcFile.MarkAsFailed(ex.Message);
                        await repo.UpdateAsync(ifcFile, stoppingToken);
                    }
                }
                catch (Exception inner)
                {
                    _logger.LogError(inner, "Failed to mark IFC file {FileId} as failed", ifcFileId);
                }
            }
        }
    }
}
