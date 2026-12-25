using BimPlatform.Application.DTOs;
using MediatR;

namespace BimPlatform.Application.ProjectMembers.Queries.GetProjectMembers;

public record GetProjectMembersQuery(Guid ProjectId) : IRequest<IReadOnlyList<ProjectMemberDto>>;
