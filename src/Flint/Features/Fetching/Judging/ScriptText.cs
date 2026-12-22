using System.Globalization;

namespace Flint.Features.Fetching.Judging;

/// <summary>
/// Counts what a script holds to be read by people: the text of its string literals, without markup, code, addresses
/// and keys. It reads the script once from start to end, whatever it is.
/// </summary>
internal ref struct ScriptText(ReadOnlySpan<char> script)
{
    private const int LettersOfEscape = 4;

    // A word of them is mostly shorter, and the labels of buttons don't count in other languages either
    private const int LettersOfPhrase = 5;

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
        var unspaced = 0;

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
            if (IsOfUnspacedScript(character)) unspaced++;
            wasSpace = isSpace;
        }

        // Half of it at least, since an address or a key may hold a few of them
        hasWords |= unspaced >= LettersOfPhrase && unspaced * 2 >= count;

        return hasWords && !isCode
            ? count
            : 0;
    }

    // Thai and Lao, Burmese, Khmer, Japanese kana and Chinese characters: no space divides their words
    private static bool IsOfUnspacedScript(char character) =>
        character
            is (>= '\u0E00' and <= '\u0EFF')
            or (>= '\u1000' and <= '\u109F')
            or (>= '\u1780' and <= '\u17FF')
            or (>= '\u3040' and <= '\u30FF')
            or (>= '\u3400' and <= '\u4DBF')
            or (>= '\u4E00' and <= '\u9FFF');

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
