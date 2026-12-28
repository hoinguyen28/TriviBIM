using BimPlatform.Application.DTOs;
using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using MediatR;

namespace BimPlatform.Application.Models.Commands.CreateModel;

public class CreateModelCommandHandler(IModelRepository models) : IRequestHandler<CreateModelCommand, ModelDto>
{
    public async Task<ModelDto> Handle(CreateModelCommand request, CancellationToken ct)
    {
        var model = new Model(request.ProjectId, request.Name!.Trim());
        await models.AddAsync(model, ct);
        var overview = await models.GetOverviewAsync(request.ProjectId, model.Id, ct)
            ?? throw new ModelNotFoundException(model.Id);
        return ModelDto.From(overview);
    }
}
