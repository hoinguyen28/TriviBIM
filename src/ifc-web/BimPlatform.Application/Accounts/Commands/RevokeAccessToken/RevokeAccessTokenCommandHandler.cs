using BimPlatform.Application.Common.Interfaces;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using MediatR;

namespace BimPlatform.Application.Accounts.Commands.RevokeAccessToken;

public class RevokeAccessTokenCommandHandler(ISignInRepository signIns, ICurrentUserService currentUser, TimeProvider clock)
    : IRequestHandler<RevokeAccessTokenCommand>
{
    public async Task Handle(RevokeAccessTokenCommand request, CancellationToken ct)
    {
        if (!await signIns.TryRemoveTokenAsync(request.TokenId, currentUser.AccountId, clock.GetUtcNow(), ct))
            throw new AccessTokenNotFoundException(request.TokenId);
    }
}
