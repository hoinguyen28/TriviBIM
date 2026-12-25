using BimPlatform.Application.Accounts.Rules;
using FluentValidation;

namespace BimPlatform.Application.Accounts.Commands.ResetPassword;

public class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator() => RuleFor(x => x.NewPassword).NewPassword();
}
