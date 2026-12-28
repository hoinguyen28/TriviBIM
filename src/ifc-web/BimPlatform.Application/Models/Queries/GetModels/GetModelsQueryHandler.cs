using BimPlatform.Application.DTOs;
using BimPlatform.Domain.Interfaces.Repositories;
using MediatR;

namespace BimPlatform.Application.Models.Queries.GetModels;

public class GetModelsQueryHandler(IModelRepository models) : IRequestHandler<GetModelsQuery, IReadOnlyList<ModelDto>>
{
    public async Task<IReadOnlyList<ModelDto>> Handle(GetModelsQuery request, CancellationToken ct)
        => (await models.GetOverviewsAsync(request.ProjectId, ct)).Select(ModelDto.From).ToList();
}
