namespace BimPlatform.Application.Common.Validation;

public static class TextRules
{
    public static bool IsRequiredText(string? value, int maxLength)
        => value?.Trim().Length >= 1 && value.Trim().Length <= maxLength && IsStorable(value);

    public static bool IsOptionalText(string? value, int maxLength)
        => value is null || (value.Length <= maxLength && IsStorable(value));

    // PostgreSQL text cannot hold NUL.
    private static bool IsStorable(string value) => !value.Contains('\0');
}
