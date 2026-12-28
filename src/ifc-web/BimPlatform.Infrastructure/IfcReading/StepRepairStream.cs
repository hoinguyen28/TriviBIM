using System.Runtime.InteropServices;

namespace BimPlatform.Infrastructure.IfcReading;

/// <summary>
/// Passes a STEP file on in a form in which xBIM loses nothing: texts repaired by <see cref="StepText"/>, numbers by
/// <see cref="StepToken"/>, and no comments. xBIM does not find an instance whose number and "=" are apart.
/// </summary>
public sealed class StepRepairStream(Stream file) : Stream
{
    private enum Place { Code, Token, Slash, Comment, CommentStar, Text, TextQuote }

    private const byte Quote = (byte)'\'';

    private readonly byte[] _input = new byte[81920];
    private readonly StepToken _tokens = new();
    private readonly List<byte> _token = [];
    private readonly List<byte> _text = [];
    private readonly List<byte> _output = [];
    private int _position;
    private Place _place = Place.Code;
    private bool _isAfterInstance;
    private bool _isAtEnd;

    /// <summary>The error of the file itself, which a parser may have replaced by its own.</summary>
    public Exception? FileError { get; private set; }

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    public override int Read(Span<byte> buffer)
    {
        while (_position == _output.Count && !_isAtEnd) ReadOn();

        var ready = CollectionsMarshal.AsSpan(_output)[_position..];
        var count = Math.Min(ready.Length, buffer.Length);
        ready[..count].CopyTo(buffer);
        _position += count;
        return count;
    }

    public override void Flush() { }
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    private void ReadOn()
    {
        _output.Clear();
        _position = 0;

        var count = ReadFile();
        foreach (var value in _input.AsSpan(0, count)) Take(value);
        if (count > 0) return;

        _isAtEnd = true;
        if (_place == Place.Token) EndToken();
        if (_place == Place.Slash) _output.Add((byte)'/');
        if (_place is Place.Text or Place.TextQuote) EndText(isClosed: _place == Place.TextQuote);
    }

    private int ReadFile()
    {
        try
        {
            return file.Read(_input);
        }
        catch (Exception ex)
        {
            FileError = ex;
            throw;
        }
    }

    private void Take(byte value)
    {
        switch (_place)
        {
            case Place.Text:
                if (value == Quote) _place = Place.TextQuote;
                else _text.Add(value);
                return;
            case Place.TextQuote when value == Quote:
                _text.Add(Quote);
                _text.Add(Quote);
                _place = Place.Text;
                return;
            case Place.TextQuote:
                EndText(isClosed: true);
                break;
            case Place.Comment or Place.CommentStar:
                TakeInComment(value);
                return;
            case Place.Slash when value == (byte)'*':
                _place = Place.Comment;
                return;
            case Place.Slash:
                _output.Add((byte)'/');
                _place = Place.Code;
                break;
            case Place.Token when !IsTokenPart(value):
                EndToken();
                break;
        }
        TakeCode(value);
    }

    private void TakeCode(byte value)
    {
        if (IsTokenPart(value))
        {
            _token.Add(value);
            _place = Place.Token;
            _isAfterInstance = false;
            return;
        }
        if (value == (byte)'/')
        {
            _place = Place.Slash;
            return;
        }
        if (_isAfterInstance && IsSpace(value)) return;

        _isAfterInstance = false;
        _output.Add(value);
        if (value == Quote) _place = Place.Text;
    }

    private void TakeInComment(byte value)
    {
        if (_place == Place.CommentStar && value == (byte)'/')
        {
            if (!_isAfterInstance) _output.Add((byte)' ');
            _place = Place.Code;
            return;
        }
        _place = value == (byte)'*' ? Place.CommentStar : Place.Comment;
    }

    private void EndToken()
    {
        _tokens.Repair(CollectionsMarshal.AsSpan(_token), _output);
        _isAfterInstance = _token[0] == (byte)'#';
        _token.Clear();
        _place = Place.Code;
    }

    private void EndText(bool isClosed)
    {
        StepText.Repair(CollectionsMarshal.AsSpan(_text), _output);
        if (isClosed) _output.Add(Quote);
        _text.Clear();
        _place = Place.Code;
    }

    private static bool IsTokenPart(byte value)
        => char.IsAsciiLetterOrDigit((char)value) || value is (byte)'#' or (byte)'.' or (byte)'+' or (byte)'-' or (byte)'_';

    private static bool IsSpace(byte value) => value is (byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n';
}
