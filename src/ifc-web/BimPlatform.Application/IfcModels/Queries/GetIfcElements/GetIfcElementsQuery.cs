using BimPlatform.Application.Common.Models;
using BimPlatform.Application.DTOs;
using MediatR;

namespace BimPlatform.Application.IfcModels.Queries.GetIfcElements;

public record GetIfcElementsQuery(
    Guid ProjectId,
    Guid ModelId,
    Guid VersionId,
    string? TypeFilter = null,
    string? StoreyFilter = null,
    string? SearchTerm = null,
    string? Tag = null,
    string? GlobalId = null,
    int PageNumber = 1,
    int PageSize = 50) : IRequest<PagedResult<IfcElementDto>>;
