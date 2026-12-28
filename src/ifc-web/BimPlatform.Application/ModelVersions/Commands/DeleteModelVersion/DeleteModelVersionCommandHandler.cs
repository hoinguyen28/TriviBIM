using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using BimPlatform.Domain.Interfaces.Services;
using MediatR;

namespace BimPlatform.Application.ModelVersions.Commands.DeleteModelVersion;

public class DeleteModelVersionCommandHandler(IModelVersionRepository versions, IUnusedFileCleanup cleanup)
    : IRequestHandler<DeleteModelVersionCommand>
{
    public async Task Handle(DeleteModelVersionCommand request, CancellationToken ct)
    {
        if (!await versions.TryDeleteAsync(request.ProjectId, request.ModelId, request.Id, ct))
            throw new ModelVersionNotFoundException(request.Id);
        cleanup.Request();
    }
}
