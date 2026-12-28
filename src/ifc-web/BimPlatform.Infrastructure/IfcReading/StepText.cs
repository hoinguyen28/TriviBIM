using System.Buffers;
using System.Text;
using System.Text.Unicode;

namespace BimPlatform.Infrastructure.IfcReading;

/// <summary>
/// The encoded forms in the texts of a STEP file. A broken one makes xBIM lose the instances behind it without an error,
/// so its backslash is turned into a plain character. Texts that are written in UTF-8, which the standard does not
/// allow but some programs do, are encoded.
/// </summary>
public static class StepText
{
    private const byte Backslash = (byte)'\\';
    private const byte FirstAlphabet = (byte)'A';

    private static readonly SearchValues<byte> Ascii = SearchValues.Create([.. Enumerable.Range(0, 128).Select(b => (byte)b)]);

    /// <param name="content">The text between its quotes; quotes inside are doubled.</param>
    public static void Repair(ReadOnlySpan<byte> content, List<byte> result)
    {
        var isUtf8 = content.ContainsAnyExcept(Ascii) && Utf8.IsValid(content);
        var alphabet = FirstAlphabet;
        while (content.IndexOf(Backslash) is var start and >= 0)
        {
            AddPlain(content[..start], isUtf8, result);
            content = content[start..];

            if (content.StartsWith(@"\S\'"u8))
            {
                AddCodeOfQuote(alphabet, result);
                content = content[Math.Min(5, content.Length)..];
                continue;
            }

            var length = LengthOfForm(content);
            if (length == 4 && content[1] == (byte)'P') alphabet = content[2];
            if (length == 0) result.Add(Backslash);
            length = Math.Max(length, 1);
            result.AddRange(content[..length]);
            content = content[length..];
        }
        AddPlain(content, isUtf8, result);
    }

    private static void AddPlain(ReadOnlySpan<byte> text, bool isUtf8, List<byte> result)
    {
        while (isUtf8 && text.IndexOfAnyExcept(Ascii) is var start and >= 0)
        {
            result.AddRange(text[..start]);
            text = text[start..];
            var end = text.IndexOfAny(Ascii);
            if (end < 0) end = text.Length;
            foreach (var rune in Encoding.UTF8.GetString(text[..end]).EnumerateRunes())
                result.AddRange(Encoding.ASCII.GetBytes(rune.IsBmp ? $@"\X2\{rune.Value:X4}\X0\" : $@"\X4\{rune.Value:X8}\X0\"));
            text = text[end..];
        }
        result.AddRange(text);
    }

    // xBIM takes only one of the two quotes of \S\''; this gives the same character without a quote.
    private static void AddCodeOfQuote(byte alphabet, List<byte> result)
    {
        var encoding = CodePagesEncodingProvider.Instance.GetEncoding($"iso-8859-{alphabet - FirstAlphabet + 1}") ?? Encoding.Latin1;
        var character = encoding.GetString([(byte)'\'' + 128])[0];
        result.AddRange(Encoding.ASCII.GetBytes($@"\X2\{(int)character:X4}\X0\"));
    }

    private static int LengthOfForm(ReadOnlySpan<byte> text)
    {
        if (text.StartsWith(@"\\"u8)) return 2;
        if (text.StartsWith(@"\S\"u8)) return text.Length > 3 && text[3] is >= 0x20 and < 0x7F ? 4 : 0;
        if (text.StartsWith(@"\P"u8)) return text.Length > 3 && text[2] is >= FirstAlphabet and <= (byte)'I' && text[3] == Backslash ? 4 : 0;
        if (text.StartsWith(@"\X\"u8)) return HexLength(text[3..]) >= 2 ? 5 : 0;
        if (text.StartsWith(@"\X2\"u8)) return LengthOfHexForm(text, 4);
        if (text.StartsWith(@"\X4\"u8)) return LengthOfHexForm(text, 8);
        return 0;
    }

    private static int LengthOfHexForm(ReadOnlySpan<byte> text, int digitsPerCharacter)
    {
        var digits = HexLength(text[4..]);
        var isValid = digits > 0 && digits % digitsPerCharacter == 0 && text[(4 + digits)..].StartsWith(@"\X0\"u8);
        return isValid ? 4 + digits + 4 : 0;
    }

    private static int HexLength(ReadOnlySpan<byte> text)
    {
        var length = 0;
        while (length < text.Length && char.IsAsciiHexDigit((char)text[length])) length++;
        return length;
    }
}
