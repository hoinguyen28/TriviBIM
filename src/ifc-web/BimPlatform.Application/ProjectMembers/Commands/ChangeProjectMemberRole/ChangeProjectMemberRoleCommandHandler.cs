using BimPlatform.Application.DTOs;
using BimPlatform.Application.ProjectMembers.Rules;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using MediatR;

namespace BimPlatform.Application.ProjectMembers.Commands.ChangeProjectMemberRole;

public class ChangeProjectMemberRoleCommandHandler(IProjectMemberRepository members)
    : IRequestHandler<ChangeProjectMemberRoleCommand, ProjectMemberDto>
{
    public async Task<ProjectMemberDto> Handle(ChangeProjectMemberRoleCommand request, CancellationToken ct)
    {
        var result = await members.ChangeRoleAsync(request.ProjectId, request.UserId, ProjectRoleNames.Parse(request.Role!), ct);
        result.ThrowIfRefused(request.UserId);

        var member = await members.GetAsync(request.ProjectId, request.UserId, ct)
            ?? throw new ProjectMemberNotFoundException(request.UserId);
        return ProjectMemberDto.From(member);
    }
}
