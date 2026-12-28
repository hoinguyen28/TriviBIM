using BimPlatform.Application.DTOs;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using MediatR;

namespace BimPlatform.Application.IfcModels.Queries.GetIfcModel;

public class GetIfcModelQueryHandler : IRequestHandler<GetIfcModelQuery, IfcModelDto>
{
    private readonly IIfcModelRepository _modelRepository;

    public GetIfcModelQueryHandler(IIfcModelRepository modelRepository)
        => _modelRepository = modelRepository;

    public async Task<IfcModelDto> Handle(GetIfcModelQuery request, CancellationToken ct)
    {
        var model = await _modelRepository.GetOfVersionAsync(request.ProjectId, request.ModelId, request.VersionId, ct)
            ?? throw new IfcModelNotFoundException(request.VersionId);

        return new IfcModelDto(
            model.Id, model.VersionId, model.SchemaVersion,
            model.ProjectName, model.SiteName, model.BuildingName,
            model.ElementCount, model.CreatedAt);
    }
}
