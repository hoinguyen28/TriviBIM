using BimPlatform.Application.DTOs;
using BimPlatform.Domain.Interfaces.Repositories;
using MediatR;

namespace BimPlatform.Application.Accounts.Queries.GetUsers;

public class GetUsersQueryHandler(IUserAccountRepository users) : IRequestHandler<GetUsersQuery, IReadOnlyList<UserAccountDto>>
{
    public async Task<IReadOnlyList<UserAccountDto>> Handle(GetUsersQuery request, CancellationToken ct)
        => (await users.GetAllAsync(ct)).Select(UserAccountDto.From).ToList();
}
