using BimPlatform.Application.DTOs;
using MediatR;

namespace BimPlatform.Application.IfcFiles.Queries.GetIfcFile;

public record GetIfcFileQuery(Guid ProjectId, Guid Id) : IRequest<IfcFileDto>;
