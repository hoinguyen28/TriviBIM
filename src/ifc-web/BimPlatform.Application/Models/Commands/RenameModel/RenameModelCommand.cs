using BimPlatform.Application.DTOs;
using MediatR;

namespace BimPlatform.Application.Models.Commands.RenameModel;

public record RenameModelCommand(Guid ProjectId, Guid Id, string? Name) : IRequest<ModelDto>;
