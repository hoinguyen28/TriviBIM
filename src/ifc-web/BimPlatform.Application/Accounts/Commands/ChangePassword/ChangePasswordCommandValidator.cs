using BimPlatform.Application.Accounts.Rules;
using FluentValidation;

namespace BimPlatform.Application.Accounts.Commands.ChangePassword;

public class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(x => x.CurrentPassword).NotNull();
        RuleFor(x => x.NewPassword).NewPassword();
    }
}
