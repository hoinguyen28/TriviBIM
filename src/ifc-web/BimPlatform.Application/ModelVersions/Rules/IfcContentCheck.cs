using System.Text;

namespace BimPlatform.Application.ModelVersions.Rules;

/// <summary>
/// Tells whether a file is a complete IFC file in STEP text form. It is fed piece by piece while the file is
/// uploaded, so a large file is neither held in memory nor read twice.
/// </summary>
public sealed class IfcContentCheck
{
    private static ReadOnlySpan<byte> ByteOrderMark => [0xEF, 0xBB, 0xBF];
    private static ReadOnlySpan<byte> FirstWord => "ISO-10303-21;"u8;
    private static ReadOnlySpan<byte> LastWord => "END-ISO-10303-21;"u8;
    private static ReadOnlySpan<byte> WhiteSpace => " \t\r\n\f\v"u8;

    private enum Stage
    {
        ByteOrderMark,
        WhiteSpace,
        FirstWord,
        Header,
        Accepted,
        Refused
    }

    private readonly StepHeaderScanner _header = new();
    private Stage _stage = Stage.ByteOrderMark;
    private int _matched;
    private byte[] _end = [];
    private bool _spaceFollowsEnd;

    /// <summary>Counts for everything that was added so far.</summary>
    public bool IsCompleteIfc => _stage == Stage.Accepted && Ascii.EqualsIgnoreCase(_end, LastWord);

    public void Add(ReadOnlySpan<byte> piece)
    {
        RememberEnd(piece);
        for (var i = 0; i < piece.Length && _stage < Stage.Accepted; i++)
            Read(piece[i]);
    }

    private void Read(byte value)
    {
        switch (_stage)
        {
            case Stage.ByteOrderMark when value == ByteOrderMark[_matched]:
                if (++_matched == ByteOrderMark.Length) GoTo(Stage.WhiteSpace);
                return;
            case Stage.ByteOrderMark:
                GoTo(_matched == 0 ? Stage.WhiteSpace : Stage.Refused);
                if (_stage == Stage.WhiteSpace) Read(value);
                return;
            case Stage.WhiteSpace:
                if (WhiteSpace.Contains(value)) return;
                GoTo(Stage.FirstWord);
                Read(value);
                return;
            case Stage.FirstWord:
                if (char.ToUpperInvariant((char)value) != FirstWord[_matched]) GoTo(Stage.Refused);
                else if (++_matched == FirstWord.Length) GoTo(Stage.Header);
                return;
            case Stage.Header:
                _header.Read(value);
                if (_header.NamesIfcSchema is { } isIfc) GoTo(isIfc ? Stage.Accepted : Stage.Refused);
                return;
        }
    }

    private void GoTo(Stage stage) => (_stage, _matched) = (stage, 0);

    private void RememberEnd(ReadOnlySpan<byte> piece)
    {
        var text = piece.TrimEnd(WhiteSpace);
        if (text.Length >= LastWord.Length)
            _end = text[^LastWord.Length..].ToArray();
        else if (text.Length > 0)
        {
            byte[] joined = [.. _end, .. _spaceFollowsEnd ? " "u8 : [], .. text];
            _end = joined[^Math.Min(joined.Length, LastWord.Length)..];
        }
        _spaceFollowsEnd = text.Length < piece.Length || (text.Length == 0 && _spaceFollowsEnd);
    }
}
