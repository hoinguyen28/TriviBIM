using BimPlatform.Application.DTOs;
using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using BimPlatform.Domain.Interfaces.Services;
using MediatR;

namespace BimPlatform.Application.Accounts.Commands.CreateUser;

public class CreateUserCommandHandler(IUserAccountRepository users, IPasswordHasher hasher, TimeProvider clock)
    : IRequestHandler<CreateUserCommand, UserAccountDto>
{
    public async Task<UserAccountDto> Handle(CreateUserCommand request, CancellationToken ct)
    {
        var user = new UserAccount(request.Username!, request.DisplayName!.Trim(), hasher.Hash(request.Password!),
            request.IsAdmin!.Value, clock.GetUtcNow());
        return await users.TryAddAsync(user, ct) ? UserAccountDto.From(user) : throw new UsernameTakenException();
    }
}
