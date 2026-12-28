using BimPlatform.Application.DTOs;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using MediatR;

namespace BimPlatform.Application.Models.Queries.GetModel;

public class GetModelQueryHandler(IModelRepository models) : IRequestHandler<GetModelQuery, ModelDto>
{
    public async Task<ModelDto> Handle(GetModelQuery request, CancellationToken ct)
        => ModelDto.From(await models.GetOverviewAsync(request.ProjectId, request.Id, ct)
            ?? throw new ModelNotFoundException(request.Id));
}
