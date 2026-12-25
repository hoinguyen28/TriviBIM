using BimPlatform.Application.Accounts.Rules;
using FluentValidation;

namespace BimPlatform.Application.Accounts.Commands.CreateUser;

public class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator()
    {
        RuleFor(x => x.Username).Username();
        RuleFor(x => x.DisplayName).DisplayText();
        RuleFor(x => x.Password).NewPassword()
            .Must((command, password) => !AccountRules.EqualsUsername(password, command.Username))
            .WithMessage(AccountRuleExtensions.PasswordEqualsUsername);
        RuleFor(x => x.IsAdmin).NotNull();
    }
}
