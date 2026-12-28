using BimPlatform.Application.DTOs;
using MediatR;

namespace BimPlatform.Application.Models.Queries.GetModels;

public record GetModelsQuery(Guid ProjectId) : IRequest<IReadOnlyList<ModelDto>>;
