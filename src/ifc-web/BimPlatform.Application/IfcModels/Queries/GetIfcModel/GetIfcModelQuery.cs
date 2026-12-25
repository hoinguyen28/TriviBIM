using BimPlatform.Application.DTOs;
using MediatR;

namespace BimPlatform.Application.IfcModels.Queries.GetIfcModel;

public record GetIfcModelQuery(Guid ProjectId, Guid IfcFileId) : IRequest<IfcModelDto>;
