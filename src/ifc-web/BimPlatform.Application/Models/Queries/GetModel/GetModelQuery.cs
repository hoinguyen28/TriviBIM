using BimPlatform.Application.DTOs;
using MediatR;

namespace BimPlatform.Application.Models.Queries.GetModel;

public record GetModelQuery(Guid ProjectId, Guid Id) : IRequest<ModelDto>;
