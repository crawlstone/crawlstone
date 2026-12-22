using System.Globalization;
using Flint.Features.Fetching.Judging;

namespace Flint.Features.Fetching.Http;

/// <summary>The redirect a page declares in its markup.</summary>
internal static class MetaRefresh
{
    private const string Url = "url";

    // A longer one is a page that reloads itself or a notice meant to be read
    private const int LongestSeconds = 5;

    /// <summary>Longer than any refresh that is followed takes, and the page's own load ahead of it.</summary>
    public static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(LongestSeconds + 3);

    /// <summary>The target of a refresh within five seconds, as the page wrote it, or null.</summary>
    public static string? Read(string html) =>
        HtmlOutline.Read(html).Refresh is { } content
            ? TargetIn(content)
            : null;

    /// <summary>The same from the `content` of its element.</summary>
    public static string? TargetIn(string content) => TargetOf(content.AsSpan().Trim());

    // `0; url=/next` in all the spellings browsers take, read by hand since a hostile one stalls a regular expression
    private static string? TargetOf(ReadOnlySpan<char> content)
    {
        var digits = content.IndexOfAnyExceptInRange('0', '9');
        if (digits <= 0) return null;

        var isSoon = int.TryParse(content[..digits], NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)
            && seconds <= LongestSeconds;

        if (!isSoon) return null;

        var target = content[digits..].TrimStart(".0123456789").TrimStart("; ,\t\r\n");
        if (target.StartsWith(Url, StringComparison.OrdinalIgnoreCase) && target[Url.Length..].TrimStart() is ['=', ..])
            target = target[Url.Length..].TrimStart()[1..];

        target = target.Trim().Trim("\"'");

        return target.IsEmpty
            ? null
            : target.ToString();
    }
}
