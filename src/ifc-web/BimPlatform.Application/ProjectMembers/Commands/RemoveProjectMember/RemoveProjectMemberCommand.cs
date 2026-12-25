using MediatR;

namespace BimPlatform.Application.ProjectMembers.Commands.RemoveProjectMember;

public record RemoveProjectMemberCommand(Guid ProjectId, Guid UserId) : IRequest;
