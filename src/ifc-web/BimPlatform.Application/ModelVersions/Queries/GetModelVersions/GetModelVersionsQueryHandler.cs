using BimPlatform.Application.DTOs;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using MediatR;

namespace BimPlatform.Application.ModelVersions.Queries.GetModelVersions;

public class GetModelVersionsQueryHandler(IModelRepository models, IModelVersionRepository versions)
    : IRequestHandler<GetModelVersionsQuery, IReadOnlyList<ModelVersionDto>>
{
    public async Task<IReadOnlyList<ModelVersionDto>> Handle(GetModelVersionsQuery request, CancellationToken ct)
    {
        var all = await versions.GetAllAsync(request.ProjectId, request.ModelId, ct);
        if (all.Count == 0 && await models.GetOverviewAsync(request.ProjectId, request.ModelId, ct) is null)
            throw new ModelNotFoundException(request.ModelId);
        return all.Select(ModelVersionDto.From).ToList();
    }
}
