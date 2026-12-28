using BimPlatform.Application.DTOs;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using MediatR;

namespace BimPlatform.Application.IfcElements.Queries.GetIfcElement;

public class GetIfcElementQueryHandler : IRequestHandler<GetIfcElementQuery, IfcElementDetailDto>
{
    private readonly IIfcElementRepository _elementRepository;

    public GetIfcElementQueryHandler(IIfcElementRepository elementRepository)
        => _elementRepository = elementRepository;

    public async Task<IfcElementDetailDto> Handle(GetIfcElementQuery request, CancellationToken ct)
    {
        var element = await _elementRepository.GetInProjectAsync(request.ProjectId, request.Id, ct)
            ?? throw new IfcElementNotFoundException(request.Id);

        var bboxDto = element.BoundingBox is { } bb
            ? new BoundingBoxDto(bb.MinX, bb.MinY, bb.MinZ, bb.MaxX, bb.MaxY, bb.MaxZ)
            : null;

        // The database has no order of its own, so without this the answer could change between two requests.
        var propertySets = element.PropertySets
            .OrderBy(ps => ps.SetName, StringComparer.Ordinal)
            .ThenBy(ps => ps.PropertyName, StringComparer.Ordinal)
            .ThenBy(ps => ps.Value, StringComparer.Ordinal)
            .GroupBy(ps => ps.SetName)
            .Select(g => new PropertySetGroupDto(
                g.Key,
                g.Select(p => new PropertyDto(p.PropertyName, p.Value, p.Unit, p.DataType))
                    .ToList()))
            .ToList();

        return new IfcElementDetailDto(
            element.Id, element.GlobalId.Value, element.Name, element.Description,
            element.ElementType.ToString(), element.IfcType, element.StoreyName, element.Tag, element.LongName,
            bboxDto, propertySets);
    }
}
