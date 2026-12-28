using System.Globalization;
using System.Text;

namespace BimPlatform.Infrastructure.IfcReading;

/// <summary>
/// The numbers of a STEP file outside its texts. The standard sets no limit, but xBIM wraps numbers that are too large
/// around: one instance then replaces another, and a value becomes another value.
/// </summary>
public class StepToken
{
    /// <summary>Stands for a whole number that is too large. A missing value would be read as 0.</summary>
    public const long TooLargeInteger = long.MinValue;

    private const int FirstReplacement = 2_000_000_000;
    private const int DigitsThatAlwaysFit = 9;

    private static readonly byte[] TooLarge = Encoding.ASCII.GetBytes(TooLargeInteger.ToString(CultureInfo.InvariantCulture));

    private readonly Dictionary<string, int> _replacements = [];

    public void Repair(ReadOnlySpan<byte> token, List<byte> result)
    {
        if (token.Length > DigitsThatAlwaysFit && token[0] == (byte)'#') RepairInstance(token[1..], result);
        else if (token.Length > DigitsThatAlwaysFit && IsTooLargeInteger(token)) result.AddRange(TooLarge);
        else result.AddRange(token);
    }

    // Every number from the first replacement on is replaced, so a replacement cannot meet a number of the file.
    private void RepairInstance(ReadOnlySpan<byte> digits, List<byte> result)
    {
        result.Add((byte)'#');
        if (!IsNumber(digits) || (int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number < FirstReplacement))
        {
            result.AddRange(digits);
            return;
        }

        var name = Encoding.ASCII.GetString(digits.TrimStart((byte)'0'));
        if (!_replacements.TryGetValue(name, out var replacement))
            _replacements[name] = replacement = FirstReplacement + _replacements.Count;
        result.AddRange(Encoding.ASCII.GetBytes(replacement.ToString(CultureInfo.InvariantCulture)));
    }

    private static bool IsTooLargeInteger(ReadOnlySpan<byte> token)
        => IsNumber(token[0] is (byte)'+' or (byte)'-' ? token[1..] : token)
            && !long.TryParse(token, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _);

    private static bool IsNumber(ReadOnlySpan<byte> text) => text.Length > 0 && !text.ContainsAnyExceptInRange((byte)'0', (byte)'9');
}
