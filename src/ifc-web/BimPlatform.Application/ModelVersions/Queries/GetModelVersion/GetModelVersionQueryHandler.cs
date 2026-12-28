using BimPlatform.Application.DTOs;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using MediatR;

namespace BimPlatform.Application.ModelVersions.Queries.GetModelVersion;

public class GetModelVersionQueryHandler(IModelVersionRepository versions) : IRequestHandler<GetModelVersionQuery, ModelVersionDto>
{
    public async Task<ModelVersionDto> Handle(GetModelVersionQuery request, CancellationToken ct)
        => ModelVersionDto.From(await versions.GetAsync(request.ProjectId, request.ModelId, request.Id, ct)
            ?? throw new ModelVersionNotFoundException(request.Id));
}
