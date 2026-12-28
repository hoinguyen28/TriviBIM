using MediatR;

namespace BimPlatform.Application.Models.Commands.DeleteModel;

public record DeleteModelCommand(Guid ProjectId, Guid Id) : IRequest;
