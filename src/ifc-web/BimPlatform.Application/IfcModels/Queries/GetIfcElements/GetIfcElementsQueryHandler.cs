using BimPlatform.Application.Common.Models;
using BimPlatform.Application.DTOs;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using MediatR;

namespace BimPlatform.Application.IfcModels.Queries.GetIfcElements;

public class GetIfcElementsQueryHandler : IRequestHandler<GetIfcElementsQuery, PagedResult<IfcElementDto>>
{
    private readonly IIfcModelRepository _modelRepository;
    private readonly IIfcElementRepository _elementRepository;

    public GetIfcElementsQueryHandler(IIfcModelRepository modelRepository, IIfcElementRepository elementRepository)
    {
        _modelRepository = modelRepository;
        _elementRepository = elementRepository;
    }

    public async Task<PagedResult<IfcElementDto>> Handle(GetIfcElementsQuery request, CancellationToken ct)
    {
        var model = await _modelRepository.GetOfVersionAsync(request.ProjectId, request.ModelId, request.VersionId, ct)
            ?? throw new IfcModelNotFoundException(request.VersionId);

        var (items, totalCount) = await _elementRepository.GetByModelAsync(
            model.Id,
            request.TypeFilter,
            request.StoreyFilter,
            request.SearchTerm,
            request.Tag,
            request.GlobalId,
            request.PageNumber,
            request.PageSize,
            ct);

        var dtos = items.Select(e => new IfcElementDto(
            e.Id, e.GlobalId.Value, e.Name, e.Description,
            e.ElementType.ToString(), e.IfcType, e.StoreyName, e.Tag, e.LongName)).ToList();

        return new PagedResult<IfcElementDto>(dtos, totalCount, request.PageNumber, request.PageSize);
    }
}
