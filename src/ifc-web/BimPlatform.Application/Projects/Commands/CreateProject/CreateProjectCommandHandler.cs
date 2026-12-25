using BimPlatform.Application.Common.Interfaces;
using BimPlatform.Application.DTOs;
using BimPlatform.Application.Projects.Services;
using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Enums;
using BimPlatform.Domain.Interfaces.Repositories;
using MediatR;

namespace BimPlatform.Application.Projects.Commands.CreateProject;

public class CreateProjectCommandHandler(IProjectRepository projects, ICurrentUserService currentUser, ProjectDtoFactory dtos)
    : IRequestHandler<CreateProjectCommand, ProjectDto>
{
    public async Task<ProjectDto> Handle(CreateProjectCommand request, CancellationToken ct)
    {
        var project = new Project(request.Name!.Trim(), request.Description ?? string.Empty, currentUser.AccountId);
        await projects.AddAsync(project, ct);
        return dtos.Create(new ProjectOverview(project, ProjectRole.Manager, IfcFileCount: 0));
    }
}
