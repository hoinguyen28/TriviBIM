using BimPlatform.Application.DTOs;
using MediatR;

namespace BimPlatform.Application.ModelVersions.Queries.GetModelVersion;

public record GetModelVersionQuery(Guid ProjectId, Guid ModelId, Guid Id) : IRequest<ModelVersionDto>;
