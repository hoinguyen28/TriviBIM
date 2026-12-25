using BimPlatform.Application.Common.Interfaces;
using BimPlatform.Application.DTOs;
using BimPlatform.Application.Projects.Services;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using MediatR;

namespace BimPlatform.Application.Projects.Queries.GetProject;

public class GetProjectQueryHandler(IProjectRepository projects, ICurrentUserService currentUser, ProjectDtoFactory dtos)
    : IRequestHandler<GetProjectQuery, ProjectDto>
{
    public async Task<ProjectDto> Handle(GetProjectQuery request, CancellationToken ct)
        => dtos.Create(await projects.GetOverviewAsync(request.Id, currentUser.AccountId, ct)
            ?? throw new ProjectNotFoundException(request.Id));
}
