using BimPlatform.Application.DTOs;
using MediatR;

namespace BimPlatform.Application.ModelVersions.Queries.GetModelVersions;

public record GetModelVersionsQuery(Guid ProjectId, Guid ModelId) : IRequest<IReadOnlyList<ModelVersionDto>>;
