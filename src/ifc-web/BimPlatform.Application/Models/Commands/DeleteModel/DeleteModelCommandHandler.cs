using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using BimPlatform.Domain.Interfaces.Services;
using MediatR;

namespace BimPlatform.Application.Models.Commands.DeleteModel;

public class DeleteModelCommandHandler(IModelRepository models, IUnusedFileCleanup cleanup) : IRequestHandler<DeleteModelCommand>
{
    public async Task Handle(DeleteModelCommand request, CancellationToken ct)
    {
        if (!await models.TryDeleteAsync(request.ProjectId, request.Id, ct))
            throw new ModelNotFoundException(request.Id);
        cleanup.Request();
    }
}
