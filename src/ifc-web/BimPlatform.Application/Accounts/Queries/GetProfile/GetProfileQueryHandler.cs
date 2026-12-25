using BimPlatform.Application.Common.Interfaces;
using BimPlatform.Application.DTOs;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using MediatR;

namespace BimPlatform.Application.Accounts.Queries.GetProfile;

public class GetProfileQueryHandler(IUserAccountRepository users, ICurrentUserService currentUser)
    : IRequestHandler<GetProfileQuery, UserProfileDto>
{
    public async Task<UserProfileDto> Handle(GetProfileQuery request, CancellationToken ct)
        => UserProfileDto.From(await users.GetByIdAsync(currentUser.AccountId, ct)
            ?? throw new UserAccountNotFoundException(currentUser.AccountId));
}
