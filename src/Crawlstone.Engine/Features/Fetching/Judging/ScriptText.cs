using System.Globalization;

namespace Crawlstone.Engine.Features.Fetching.Judging;

/// <summary>
/// Counts what a script holds to be read by people: the text of its string literals, without markup, code, addresses
/// and keys. It reads the script from start to end in linear time, whatever it is.
/// </summary>
internal ref struct ScriptText(ReadOnlySpan<char> script)
{
    private const int LettersOfEscape = 4;

    // A word of them is mostly shorter, and the labels of buttons don't count in other languages either
    private const int LettersOfPhrase = 5;

    // A library holds about one letter for its developers in so much code, jQuery for example
    private const int CodePerLetter = 100;

    // More than a library holds, so that a huge bundle does not swallow the text beside its code
    private const int MostForDevelopers = 1_000;

    // After these a slash begins a pattern, although they look like names
    private static readonly string[] Operators =
        ["return", "typeof", "case", "in", "of", "do", "else", "void", "delete", "throw", "new", "instanceof", "yield"];

    private readonly ReadOnlySpan<char> _script = script;

    private int _position;

    // Where the last character stands that is no space and in no comment
    private int _last = -1;

    // How much may be read in vain for the end of a pattern, so that no script is read many times over
    private int _patience = script.Length;

    public static int CountIn(ReadOnlySpan<char> script)
    {
        var text = new ScriptText(script);

        return Math.Max(0, text.Count() - Math.Min(script.Length / CodePerLetter, MostForDevelopers));
    }

    private int Count()
    {
        var count = 0;

        while (_position < _script.Length)
        {
            var character = _script[_position++];
            if (char.IsWhiteSpace(character)) continue;

            if (character == '/' && _position < _script.Length && _script[_position] is '/' or '*')
            {
                SkipComment(_script[_position]);
                continue;
            }

            if (character is '"' or '\'' or '`') count += CountLiteral(character);
            if (character == '/' && MayBeginPattern()) SkipPattern();
            _last = _position - 1;
        }

        return count;
    }

    // An apostrophe in a comment opens no literal
    private void SkipComment(char second)
    {
        var end = second == '/' ? "\n" : "*/";
        var length = _script[(_position + 1)..].IndexOf(end);
        _position = length < 0 ? _script.Length : _position + 1 + length + end.Length;
    }

    // Behind a value a slash divides; markup has one behind a `<`
    private readonly bool MayBeginPattern()
    {
        if (_last < 0) return true;

        var last = _script[_last];
        if (last is '+' or '-') return _last == 0 || _script[_last - 1] != last;
        if (IsOfName(last)) return IsBehindOperator();

        return last is '(' or ',' or '=' or ':' or '[' or '!' or '&' or '|' or '?' or '{' or ';' or '*' or '%' or '^'
            or '~' or '>';
    }

    private readonly bool IsBehindOperator()
    {
        var read = _script[..(_last + 1)];

        foreach (var name in Operators)
        {
            if (!read.EndsWith(name)) continue;
            if (read.Length == name.Length || !IsOfName(read[^(name.Length + 1)])) return true;
        }

        return false;
    }

    private static bool IsOfName(char character) => char.IsLetterOrDigit(character) || character is '_' or '$';

    // A quote or a slash in a regular expression opens nothing; one without an end on its line is none
    private void SkipPattern()
    {
        if (_patience < 0) return;

        var isInSet = false;
        var position = _position;

        while (position < _script.Length && _script[position] != '\n')
        {
            var character = _script[position++];

            if (character == '/' && !isInSet)
            {
                _position = position;
                return;
            }

            if (character == '\\') position++;
            if (character is '[' or ']') isInSet = character == '[';
        }

        _patience -= position - _position;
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
