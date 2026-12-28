using System.Text;

namespace BimPlatform.Application.ModelVersions.Rules;

/// <summary>Makes any text of a file one that the database takes: without NUL, without half characters, not too long.</summary>
public static class StoredText
{
    public static string? Clean(string? text, int maxLength)
    {
        if (text is null) return null;
        // A long text is not looked at to its end; the reserve is for the NULs that are left out.
        if (!text.Contains('\0') && text.Length > maxLength) text = text[..maxLength];

        var result = new StringBuilder(Math.Min(text.Length, maxLength));
        for (var i = 0; i < text.Length; i++)
        {
            var isPair = i + 1 < text.Length && char.IsSurrogatePair(text[i], text[i + 1]);
            if (result.Length + (isPair ? 2 : 1) > maxLength) break;
            if (isPair) result.Append(text[i]).Append(text[++i]);
            else if (IsCutPair(text, i)) break;
            else if (text[i] != '\0') result.Append(char.IsSurrogate(text[i]) ? '\uFFFD' : text[i]);
        }
        return result.ToString();
    }

    private static bool IsCutPair(string text, int index) => index == text.Length - 1 && char.IsHighSurrogate(text[index]);
}
