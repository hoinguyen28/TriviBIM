using BimPlatform.Application.ProjectMembers.Rules;
using BimPlatform.Domain.Interfaces.Repositories;
using MediatR;

namespace BimPlatform.Application.ProjectMembers.Commands.RemoveProjectMember;

public class RemoveProjectMemberCommandHandler(IProjectMemberRepository members) : IRequestHandler<RemoveProjectMemberCommand>
{
    public async Task Handle(RemoveProjectMemberCommand request, CancellationToken ct)
        => (await members.RemoveAsync(request.ProjectId, request.UserId, ct)).ThrowIfRefused(request.UserId);
}
