using BimPlatform.Application.DTOs;
using MediatR;

namespace BimPlatform.Application.ProjectMembers.Commands.AddProjectMember;

public record AddProjectMemberCommand(Guid ProjectId, string? Username, string? Role) : IRequest<ProjectMemberDto>;
