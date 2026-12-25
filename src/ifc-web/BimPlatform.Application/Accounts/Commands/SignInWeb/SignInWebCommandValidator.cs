using FluentValidation;

namespace BimPlatform.Application.Accounts.Commands.SignInWeb;

public class SignInWebCommandValidator : AbstractValidator<SignInWebCommand>
{
    public SignInWebCommandValidator()
    {
        RuleFor(x => x.Username).NotNull();
        RuleFor(x => x.Password).NotNull();
    }
}
