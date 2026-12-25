using BimPlatform.Application.Common.Exceptions;
using BimPlatform.Application.DTOs;
using BimPlatform.Application.ProjectMembers.Rules;
using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using MediatR;

namespace BimPlatform.Application.ProjectMembers.Commands.AddProjectMember;

public class AddProjectMemberCommandHandler(IProjectMemberRepository members, IUserAccountRepository users)
    : IRequestHandler<AddProjectMemberCommand, ProjectMemberDto>
{
    public async Task<ProjectMemberDto> Handle(AddProjectMemberCommand request, CancellationToken ct)
    {
        var user = await users.GetByUsernameAsync(request.Username!, ct);
        if (user is null || user.IsDisabled)
            throw new ValidationException(nameof(request.Username), "There is no active account with this user name.");

        var member = new ProjectMember(request.ProjectId, user.Id, ProjectRoleNames.Parse(request.Role!));
        if (!await members.TryAddAsync(member, ct))
            throw new AlreadyMemberException();
        return new ProjectMemberDto(user.Id, user.Username, user.DisplayName, request.Role!);
    }
}
