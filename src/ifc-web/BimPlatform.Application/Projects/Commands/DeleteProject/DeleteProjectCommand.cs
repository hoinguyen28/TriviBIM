using MediatR;

namespace BimPlatform.Application.Projects.Commands.DeleteProject;

public record DeleteProjectCommand(Guid Id) : IRequest;
