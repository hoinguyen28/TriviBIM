using BimPlatform.Application.DTOs;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using MediatR;

namespace BimPlatform.Application.Models.Commands.RenameModel;

public class RenameModelCommandHandler(IModelRepository models) : IRequestHandler<RenameModelCommand, ModelDto>
{
    public async Task<ModelDto> Handle(RenameModelCommand request, CancellationToken ct)
    {
        if (!await models.TryRenameAsync(request.ProjectId, request.Id, request.Name!.Trim(), ct))
            throw new ModelNotFoundException(request.Id);
        var overview = await models.GetOverviewAsync(request.ProjectId, request.Id, ct)
            ?? throw new ModelNotFoundException(request.Id);
        return ModelDto.From(overview);
    }
}
