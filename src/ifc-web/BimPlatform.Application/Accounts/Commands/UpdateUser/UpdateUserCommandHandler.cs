using BimPlatform.Application.DTOs;
using BimPlatform.Domain.Enums;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using MediatR;

namespace BimPlatform.Application.Accounts.Commands.UpdateUser;

public class UpdateUserCommandHandler(IUserAccountRepository users) : IRequestHandler<UpdateUserCommand, UserAccountDto>
{
    public async Task<UserAccountDto> Handle(UpdateUserCommand request, CancellationToken ct)
    {
        var result = await users.UpdateAsync(request.UserId, request.DisplayName!.Trim(),
            request.IsAdmin!.Value, request.IsDisabled!.Value, ct);
        if (result == AccountUpdateResult.LastAdministrator)
            throw new LastAdministratorException();

        var user = await users.GetByIdAsync(request.UserId, ct) ?? throw new UserAccountNotFoundException(request.UserId);
        return UserAccountDto.From(user);
    }
}
