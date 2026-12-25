using BimPlatform.Application.Accounts.Rules;
using FluentValidation;

namespace BimPlatform.Application.Accounts.Commands.UpdateUser;

public class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserCommandValidator()
    {
        RuleFor(x => x.DisplayName).DisplayText();
        RuleFor(x => x.IsAdmin).NotNull();
        RuleFor(x => x.IsDisabled).NotNull();
    }
}
