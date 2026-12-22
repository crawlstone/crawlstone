using System.Globalization;

namespace Flint.Features.Fetching.Judging;

/// <summary>
/// Counts what a script holds to be read by people: the text of its string literals, without markup, code, addresses
/// and keys. It reads the script once from start to end, whatever it is.
/// </summary>
internal ref struct ScriptText(ReadOnlySpan<char> script)
{
    private const int LettersOfEscape = 4;

    private readonly ReadOnlySpan<char> _script = script;

    private int _position;

    public static int CountIn(ReadOnlySpan<char> script)
    {
        var text = new ScriptText(script);

        return text.Count();
    }

    private int Count()
    {
        var count = 0;

        while (_position < _script.Length)
        {
            var character = _script[_position++];

            if (character is '"' or '\'' or '`')
                count += CountLiteral(character);
            else if (character == '/' && _position < _script.Length)
                SkipComment(_script[_position]);
        }

        return count;
    }

    // An apostrophe in a comment opens no literal
    private void SkipComment(char second)
    {
        if (second is not ('/' or '*')) return;

        var end = second == '/' ? "\n" : "*/";
        var length = _script[(_position + 1)..].IndexOf(end);
        _position = length < 0 ? _script.Length : _position + 1 + length + end.Length;
    }

    private int CountLiteral(char quote)
    {
        var count = 0;
        var isTag = false;
        var isCode = false;
        var hasWords = false;
        var wasSpace = true;

        while (_position < _script.Length)
        {
            var character = _script[_position++];
            if (character == quote) break;

            // Only between backticks does a literal go on; elsewhere the quote was none, as in a regular expression
            if (character == '\n' && quote != '`') return 0;
            if (character == '\\') character = ReadEscape();

            // The attributes of a tag look like code too
            if (isTag || character == '<')
            {
                isTag = character != '>';
                continue;
            }

            var isSpace = char.IsWhiteSpace(character);
            isCode |= character is '{' or '}' or '=';
            hasWords |= isSpace && !wasSpace && count > 0;
            if (!isSpace) count++;
            wasSpace = isSpace;
        }

        return hasWords && !isCode
            ? count
            : 0;
    }

    // Which character it is matters only for white space and a tag
    private char ReadEscape()
    {
        if (_position >= _script.Length) return ' ';

        var kind = _script[_position++];
        if (kind is 'n' or 'r' or 't' or '\n' or '\r') return ' ';
        if (kind != 'u' || _position + LettersOfEscape > _script.Length) return kind;

        var code = _script.Slice(_position, LettersOfEscape);
        _position += LettersOfEscape;

        return ushort.TryParse(code, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value)
            ? (char)value
            : kind;
    }
}
