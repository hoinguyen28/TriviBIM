using BimPlatform.Application.Common.Interfaces;
using BimPlatform.Domain.Interfaces.Repositories;
using MediatR;

namespace BimPlatform.Application.Accounts.Commands.SignOut;

public class SignOutCommandHandler(ISignInRepository signIns, ICurrentUserService currentUser) : IRequestHandler<SignOutCommand>
{
    public Task Handle(SignOutCommand request, CancellationToken ct) => signIns.RemoveAsync(currentUser.SignInId, ct);
}
