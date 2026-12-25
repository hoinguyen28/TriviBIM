using BimPlatform.Application.DTOs;
using MediatR;

namespace BimPlatform.Application.Projects.Queries.GetProject;

public record GetProjectQuery(Guid Id) : IRequest<ProjectDto>;
