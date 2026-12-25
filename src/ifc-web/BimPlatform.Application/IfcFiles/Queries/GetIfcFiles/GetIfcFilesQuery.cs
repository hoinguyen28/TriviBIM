using BimPlatform.Application.DTOs;
using MediatR;

namespace BimPlatform.Application.IfcFiles.Queries.GetIfcFiles;

public record GetIfcFilesQuery(Guid ProjectId) : IRequest<IReadOnlyList<IfcFileDto>>;
