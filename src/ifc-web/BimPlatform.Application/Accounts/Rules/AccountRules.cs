using System.Text.RegularExpressions;
using BimPlatform.Application.Common.Exceptions;
using BimPlatform.Application.Common.Validation;

namespace BimPlatform.Application.Accounts.Rules;

public static partial class AccountRules
{
    public const int MaxUsernameLength = 64;
    public const int MinPasswordLength = 10;
    public const int MaxPasswordLength = 128;
    public const int MaxNameLength = 100;

    [GeneratedRegex(@"\A[A-Za-z0-9._@-]{3,}\z")]
    private static partial Regex UsernamePattern();

    public static bool IsUsername(string? value) => value?.Length <= MaxUsernameLength && UsernamePattern().IsMatch(value);

    public static bool IsPasswordLength(string? value) => value?.Length is >= MinPasswordLength and <= MaxPasswordLength;

    public static bool EqualsUsername(string? password, string? username)
        => string.Equals(password, username, StringComparison.OrdinalIgnoreCase);

    public static void EnsureNotUsername(string? password, string? username, string field)
    {
        if (EqualsUsername(password, username))
            throw new ValidationException(field, AccountRuleExtensions.PasswordEqualsUsername);
    }

    public static bool IsName(string? value) => TextRules.IsRequiredText(value, MaxNameLength);
}
