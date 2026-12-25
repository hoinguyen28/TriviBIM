using BimPlatform.Application.DTOs;
using MediatR;

namespace BimPlatform.Application.Projects.Commands.CreateProject;

public record CreateProjectCommand(string? Name, string? Description) : IRequest<ProjectDto>;
