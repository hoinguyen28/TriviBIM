using BimPlatform.Application.Accounts.Rules;
using BimPlatform.Application.Accounts.Services;
using BimPlatform.Application.Common.Exceptions;
using BimPlatform.Application.Common.Interfaces;
using BimPlatform.Domain.Interfaces.Repositories;
using BimPlatform.Domain.Interfaces.Services;
using MediatR;

namespace BimPlatform.Application.Accounts.Commands.ChangePassword;

public class ChangePasswordCommandHandler(
    IUserAccountRepository users,
    CredentialVerifier credentials,
    IPasswordHasher hasher,
    ICurrentUserService currentUser,
    TimeProvider clock) : IRequestHandler<ChangePasswordCommand>
{
    public async Task Handle(ChangePasswordCommand request, CancellationToken ct)
    {
        var user = await users.GetByIdAsync(currentUser.AccountId, ct);
        if (AccountRules.EqualsUsername(request.NewPassword, user?.Username))
            throw new ValidationException(nameof(request.NewPassword), AccountRuleExtensions.PasswordEqualsUsername);

        var verified = await credentials.VerifyAsync(user, request.CurrentPassword!);
        if (verified is null || !await users.TryChangePasswordAsync(
                verified, hasher.Hash(request.NewPassword!), currentUser.SignInId, clock.GetUtcNow(), ct))
            throw new ValidationException(nameof(request.CurrentPassword), "The current password is wrong.");
    }
}
