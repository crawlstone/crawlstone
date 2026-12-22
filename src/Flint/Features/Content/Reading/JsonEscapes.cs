using System.Globalization;
using System.Text;

namespace Flint.Features.Content.Reading;

// Valid JSON that Postgres refuses all the same: an escaped U+0000, and half of a surrogate pair
public static class JsonEscapes
{
    // `\u0000`
    private const int Length = 6;

    public static string WithoutUnstorable(string json)
    {
        if (!json.Contains(@"\u", StringComparison.Ordinal)) return json;

        var kept = new StringBuilder(json.Length);
        var index = 0;

        while (index < json.Length)
        {
            var length = LengthAt(json, index);
            if (IsStorable(json, index, length)) kept.Append(json, index, length);

            index += length;
        }

        return kept.ToString();
    }

    // A pair of escapes, one escape, or a character; "\\u0000" is a backslash and no escape
    private static int LengthAt(string json, int index)
    {
        if (json[index] != '\\') return 1;
        if (CodeAt(json, index) is not { } code) return Math.Min(2, json.Length - index);

        return char.IsHighSurrogate(code) && CodeAt(json, index + Length) is { } next && char.IsLowSurrogate(next)
            ? 2 * Length
            : Length;
    }

    private static bool IsStorable(string json, int index, int length) =>
        length != Length || CodeAt(json, index) is not { } code || (code != '\0' && !char.IsSurrogate(code));

    private static char? CodeAt(string json, int index) =>
        index + Length <= json.Length
        && json[index] == '\\'
        && json[index + 1] == 'u'
        && ushort.TryParse(
            json.AsSpan(index + 2, Length - 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var code)
            ? (char)code
            : null;
}
