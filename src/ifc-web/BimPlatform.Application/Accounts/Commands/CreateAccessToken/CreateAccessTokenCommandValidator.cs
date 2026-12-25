using BimPlatform.Application.Accounts.Rules;
using FluentValidation;

namespace BimPlatform.Application.Accounts.Commands.CreateAccessToken;

public class CreateAccessTokenCommandValidator : AbstractValidator<CreateAccessTokenCommand>
{
    public CreateAccessTokenCommandValidator()
    {
        RuleFor(x => x.Username).NotNull();
        RuleFor(x => x.Password).NotNull();
        RuleFor(x => x.DeviceName).DisplayText();
    }
}
