using BimPlatform.Application.DTOs;
using MediatR;

namespace BimPlatform.Application.Projects.Queries.GetProjects;

public record GetProjectsQuery : IRequest<IReadOnlyList<ProjectDto>>;
