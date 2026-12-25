using BimPlatform.Application.Common.Interfaces;
using BimPlatform.Application.DTOs;
using BimPlatform.Application.Projects.Services;
using BimPlatform.Domain.Interfaces.Repositories;
using MediatR;

namespace BimPlatform.Application.Projects.Queries.GetProjects;

public class GetProjectsQueryHandler(IProjectRepository projects, ICurrentUserService currentUser, ProjectDtoFactory dtos)
    : IRequestHandler<GetProjectsQuery, IReadOnlyList<ProjectDto>>
{
    public async Task<IReadOnlyList<ProjectDto>> Handle(GetProjectsQuery request, CancellationToken ct)
        => (await projects.GetOverviewsAsync(currentUser.AccountId, includeOthers: currentUser.IsAdministrator, ct))
            .Select(dtos.Create).ToList();
}
