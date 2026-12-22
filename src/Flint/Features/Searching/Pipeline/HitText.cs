using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Flint.Features.Searching.Pipeline;

/// <summary>A provider's text as Flint hands it on: plain, of one line and of bounded length.</summary>
internal static partial class HitText
{
    // Past this a text is no title or snippet, and nothing more of it is read
    private const int MaxRead = 20_000;

    public static string? Of(string? text, int maxLength)
    {
        if (text is null) return null;

        var bounded = text.Length > MaxRead
            ? text[..MaxRead]
            : text;

        // Tags first, so a `&lt;b&gt;` a page writes about stays text
        var bare = WebUtility.HtmlDecode(Tags().Replace(bounded, ""));
        var line = Spaces().Replace(WithoutControls(bare), " ").Trim();

        return line.Length == 0
            ? null
            : Cut(line, maxLength);
    }

    /// <summary>Control characters become spaces; the marks that turn text around go.</summary>
    public static string WithoutControls(string text)
    {
        var result = new StringBuilder(text.Length);

        foreach (var character in text)
        {
            if (IsDirectionMark(character)) continue;

            result.Append(char.IsControl(character) ? ' ' : character);
        }

        return result.ToString();
    }

    private static bool IsDirectionMark(char character) =>
        character is (>= '\u202A' and <= '\u202E') or (>= '\u2066' and <= '\u2069');

    // Never half of a surrogate pair
    private static string Cut(string text, int maxLength)
    {
        if (text.Length <= maxLength) return text;

        var length = char.IsHighSurrogate(text[maxLength - 1])
            ? maxLength - 1
            : maxLength;

        return string.Create(CultureInfo.InvariantCulture, $"{text[..length].TrimEnd()}…");
    }

    // Without backtracking, or a text of nothing but openings takes seconds. A `<` before a space stays text
    [GeneratedRegex(
        @"<script\b[^<>]*>.*?</script\s*>|<style\b[^<>]*>.*?</style\s*>|<!--.*?-->|</?[a-z][^<>]*>",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant
        | RegexOptions.NonBacktracking)]
    private static partial Regex Tags();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
