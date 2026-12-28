using BimPlatform.Application.DTOs;
using MediatR;

namespace BimPlatform.Application.Models.Commands.CreateModel;

public record CreateModelCommand(Guid ProjectId, string? Name) : IRequest<ModelDto>;
