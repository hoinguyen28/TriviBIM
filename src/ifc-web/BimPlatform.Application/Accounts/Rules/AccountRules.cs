using System.Text.RegularExpressions;

namespace BimPlatform.Application.Accounts.Rules;

public static partial class AccountRules
{
    public const int MinPasswordLength = 10;
    public const int MaxPasswordLength = 128;
    public const int MaxNameLength = 100;

    [GeneratedRegex(@"\A[A-Za-z0-9._@-]{3,64}\z")]
    private static partial Regex UsernamePattern();

    public static bool IsUsername(string? value) => value is not null && UsernamePattern().IsMatch(value);

    public static bool IsPasswordLength(string? value) => value?.Length is >= MinPasswordLength and <= MaxPasswordLength;

    public static bool EqualsUsername(string? password, string? username)
        => string.Equals(password, username, StringComparison.OrdinalIgnoreCase);

    // PostgreSQL text cannot hold NUL.
    public static bool IsName(string? value)
        => value?.Trim().Length is >= 1 and <= MaxNameLength && !value.Contains('\0');
}
