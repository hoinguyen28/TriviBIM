namespace BimPlatform.Application.ModelVersions.Rules;

/// <summary>
/// Finds the first schema that the header section of a STEP file names. Reads byte by byte, because a header can be
/// longer than one piece of an upload. Names inside texts and comments do not count.
/// </summary>
public sealed class StepHeaderScanner
{
    private const string SchemaPrefix = "IFC";
    private const string SchemaEntry = "FILE_SCHEMA";
    private const string SectionEnd = "ENDSEC";

    private enum Place
    {
        Code,
        Text,
        SchemaName,
        Comment
    }

    // One longer than the longest word that matters, so that longer words do not match.
    private readonly char[] _word = new char[SchemaEntry.Length + 1];
    private int _wordLength;
    private Place _place = Place.Code;
    private bool _inSchemaEntry;
    private int _matchedPrefix;
    private char _previous;

    /// <summary>Null as long as the header has not answered it.</summary>
    public bool? NamesIfcSchema { get; private set; }

    public void Read(byte value)
    {
        var c = char.ToUpperInvariant((char)value);
        var before = _place;
        switch (_place)
        {
            case Place.SchemaName:
                ReadSchemaName(c);
                break;
            case Place.Text:
                if (c == '\'') _place = Place.Code;
                break;
            case Place.Comment:
                if (c == '/' && _previous == '*') _place = Place.Code;
                break;
            default:
                ReadCode(c);
                break;
        }
        // The marks around a comment count once: "/*/" does not end it, and "*/*" does not start another.
        _previous = _place == before ? c : '\0';
    }

    private void ReadSchemaName(char c)
    {
        if (c != SchemaPrefix[_matchedPrefix])
            NamesIfcSchema = false;
        else if (++_matchedPrefix == SchemaPrefix.Length)
            NamesIfcSchema = true;
    }

    private void ReadCode(char c)
    {
        if (char.IsAsciiLetterOrDigit(c) || c is '_' or '-')
        {
            if (_wordLength < _word.Length) _word[_wordLength++] = c;
            return;
        }

        EndWord();
        if (c == '\'')
            _place = _inSchemaEntry ? Place.SchemaName : Place.Text;
        else if (c == '*' && _previous == '/')
            _place = Place.Comment;
        else if (c == ';')
            _inSchemaEntry = false;
    }

    private void EndWord()
    {
        if (_wordLength == 0) return;
        var word = _word.AsSpan(0, _wordLength);
        _inSchemaEntry = word.SequenceEqual(SchemaEntry);
        if (word.SequenceEqual(SectionEnd)) NamesIfcSchema = false;
        _wordLength = 0;
    }
}
