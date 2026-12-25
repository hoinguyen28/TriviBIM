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
        var model = await _modelRepository.GetInProjectAsync(request.ProjectId, request.IfcFileId, ct)
            ?? throw new IfcModelNotFoundException(request.IfcFileId);

        return new IfcModelDto(
            model.Id, model.IfcFileId, model.SchemaVersion,
            model.ProjectName, model.SiteName, model.BuildingName,
            model.ElementCount, model.CreatedAt);
    }
}
