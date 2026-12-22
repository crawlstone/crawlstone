using System.Net;
using System.Text.RegularExpressions;

namespace Flint.Features.Searching.Providers;

/// <summary>The words of a text that a provider may send with HTML in it. They are text, never safe markup.</summary>
internal static partial class MarkupText
{
    // Past this a text is no title or snippet, and nothing more of it is read
    private const int MaxRead = 20_000;

    // Only what HTML knows, with attributes or without: `List<T>` is no element
    private const string Elements =
        "a|abbr|b|big|blockquote|cite|code|dd|del|div|dl|dt|em|embed|font|h[1-6]|i|iframe|img|input|ins|kbd|li|mark|ol|"
        + "object|p|pre|q|s|samp|script|small|span|strike|strong|style|sub|sup|svg|table|tbody|td|th|thead|tr|tt|u|ul|"
        + "var|wbr";

    private const string Attributes = """(\s+[a-z][a-z0-9:_-]*(\s*=\s*("[^"]*"|'[^']*'|[^\s"'<>]+)))*\s*/?""";

    private const RegexOptions Options =
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant
        | RegexOptions.NonBacktracking;

    public static string? PlainOf(string? markup)
    {
        if (markup is null) return null;

        var bounded = markup.Length > MaxRead
            ? markup[..MaxRead]
            : markup;
        var lines = Breaks().Replace(bounded, " ");

        // Tags first, so a `&lt;b&gt;` a page writes about stays text
        return WebUtility.HtmlDecode(Tags().Replace(lines, ""));
    }

    [GeneratedRegex(@"</?(br|hr)\s*/?>", Options)]
    private static partial Regex Breaks();

    // Without backtracking, or a text of nothing but openings takes seconds
    [GeneratedRegex(
        @"<script\b[^<>]*>.*?</script\s*>|<style\b[^<>]*>.*?</style\s*>|<!--.*?-->"
        + $"|</?({Elements}){Attributes}>",
        Options)]
    private static partial Regex Tags();
}
