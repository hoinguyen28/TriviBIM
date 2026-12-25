using BimPlatform.Application.Common.Interfaces;
using BimPlatform.Application.DTOs;
using BimPlatform.Domain.Enums;
using BimPlatform.Domain.Interfaces.Repositories;
using MediatR;

namespace BimPlatform.Application.Accounts.Queries.GetAccessTokens;

public class GetAccessTokensQueryHandler(ISignInRepository signIns, ICurrentUserService currentUser, TimeProvider clock)
    : IRequestHandler<GetAccessTokensQuery, IReadOnlyList<AccessTokenDto>>
{
    public async Task<IReadOnlyList<AccessTokenDto>> Handle(GetAccessTokensQuery request, CancellationToken ct)
    {
        var tokens = await signIns.GetActiveAsync(currentUser.AccountId, SignInKind.AddIn, clock.GetUtcNow(), ct);
        return tokens.Select(t => new AccessTokenDto(t.Id, t.DeviceName!, t.CreatedAt, t.ExpiresAt)).ToList();
    }
}
