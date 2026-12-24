using System.Net;
using System.Text.RegularExpressions;

namespace Crawlstone.Engine.Features.Searching.Providers;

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
        return WebUtility.HtmlDecode(WithoutElements(Blocks().Replace(lines, "")));
    }

    // A name in brackets alone, such as the `<a>` a title is about, is a tag only when its other half is there too
    private static string WithoutElements(string text)
    {
        var tags = Tags().Matches(text);
        var opened = NamesOf(tags, isClosing: false);
        var closed = NamesOf(tags, isClosing: true);

        return Tags().Replace(text, tag => IsMarkup(tag) ? "" : tag.Value);

        bool IsMarkup(Match tag)
        {
            var name = tag.Groups["name"].Value;
            var isBare = tag.Groups["rest"].Length == 0;

            return !isBare || name.Equals("wbr", StringComparison.OrdinalIgnoreCase)
                || (opened.Contains(name) && closed.Contains(name));
        }
    }

    private static HashSet<string> NamesOf(IEnumerable<Match> tags, bool isClosing) =>
        tags
            .Where(tag => tag.Value.StartsWith("</", StringComparison.Ordinal) == isClosing)
            .Select(tag => tag.Groups["name"].Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    [GeneratedRegex(@"</?(br|hr)\s*/?>", Options)]
    private static partial Regex Breaks();

    // Without backtracking, or a text of nothing but openings takes seconds
    [GeneratedRegex(@"<script\b[^<>]*>.*?</script\s*>|<style\b[^<>]*>.*?</style\s*>|<!--.*?-->", Options)]
    private static partial Regex Blocks();

    [GeneratedRegex($"</?(?<name>{Elements})(?<rest>{Attributes})>", Options)]
    private static partial Regex Tags();
}
