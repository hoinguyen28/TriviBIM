using FluentValidation;

namespace BimPlatform.Application.Accounts.Rules;

public static class AccountRuleExtensions
{
    public const string PasswordEqualsUsername = "The password must not be the user name.";

    public static IRuleBuilderOptions<T, string?> Username<T>(this IRuleBuilder<T, string?> rule)
        => rule.Must(AccountRules.IsUsername)
            .WithMessage("The user name must have 3 to 64 characters: letters a-z, digits and . _ - @.");

    public static IRuleBuilderOptions<T, string?> NewPassword<T>(this IRuleBuilder<T, string?> rule)
        => rule.Must(AccountRules.IsPasswordLength)
            .WithMessage($"The password must have {AccountRules.MinPasswordLength} to {AccountRules.MaxPasswordLength} characters.");

    public static IRuleBuilderOptions<T, string?> DisplayText<T>(this IRuleBuilder<T, string?> rule)
        => rule.Must(AccountRules.IsName)
            .WithMessage($"Enter 1 to {AccountRules.MaxNameLength} characters.");
}
