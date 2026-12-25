using BimPlatform.Application.DTOs;
using BimPlatform.Domain.Interfaces.Repositories;
using MediatR;

namespace BimPlatform.Application.ProjectMembers.Queries.GetProjectMembers;

public class GetProjectMembersQueryHandler(IProjectMemberRepository members)
    : IRequestHandler<GetProjectMembersQuery, IReadOnlyList<ProjectMemberDto>>
{
    public async Task<IReadOnlyList<ProjectMemberDto>> Handle(GetProjectMembersQuery request, CancellationToken ct)
        => (await members.GetAllAsync(request.ProjectId, ct)).Select(ProjectMemberDto.From).ToList();
}
