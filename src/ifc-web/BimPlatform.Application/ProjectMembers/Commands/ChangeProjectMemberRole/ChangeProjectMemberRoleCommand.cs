using BimPlatform.Application.DTOs;
using MediatR;

namespace BimPlatform.Application.ProjectMembers.Commands.ChangeProjectMemberRole;

public record ChangeProjectMemberRoleCommand(Guid ProjectId, Guid UserId, string? Role) : IRequest<ProjectMemberDto>;
