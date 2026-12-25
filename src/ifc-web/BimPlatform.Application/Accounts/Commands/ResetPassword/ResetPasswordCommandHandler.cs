using BimPlatform.Application.Accounts.Rules;
using BimPlatform.Application.Common.Exceptions;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using BimPlatform.Domain.Interfaces.Services;
using MediatR;

namespace BimPlatform.Application.Accounts.Commands.ResetPassword;

public class ResetPasswordCommandHandler(IUserAccountRepository users, IPasswordHasher hasher) : IRequestHandler<ResetPasswordCommand>
{
    public async Task Handle(ResetPasswordCommand request, CancellationToken ct)
    {
        var user = await users.GetByIdAsync(request.UserId, ct) ?? throw new UserAccountNotFoundException(request.UserId);
        if (AccountRules.EqualsUsername(request.NewPassword, user.Username))
            throw new ValidationException(nameof(request.NewPassword), AccountRuleExtensions.PasswordEqualsUsername);

        if (!await users.TryResetPasswordAsync(user.Id, hasher.Hash(request.NewPassword!), ct))
            throw new UserAccountNotFoundException(request.UserId);
    }
}
