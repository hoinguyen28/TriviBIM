using MediatR;

namespace BimPlatform.Application.Projects.Commands.UpdateProject;

public record UpdateProjectCommand(Guid Id, string? Name, string? Description) : IRequest;
