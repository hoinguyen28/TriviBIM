using BimPlatform.Application.DTOs;
using MediatR;

namespace BimPlatform.Application.IfcElements.Queries.GetIfcElement;

public record GetIfcElementQuery(Guid ProjectId, Guid Id) : IRequest<IfcElementDetailDto>;
