using BimPlatform.Application.ProjectMembers.Rules;
using BimPlatform.Domain.Entities;

namespace BimPlatform.Application.DTOs;

public record ProjectMemberDto(Guid UserId, string Username, string DisplayName, string Role)
{
    public static ProjectMemberDto From(ProjectMember member)
        => new(member.UserId, member.User.Username, member.User.DisplayName, ProjectRoleNames.Of(member.Role));
}
