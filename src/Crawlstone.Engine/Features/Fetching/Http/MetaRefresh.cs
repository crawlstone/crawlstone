using System.Globalization;
using Crawlstone.Engine.Features.Fetching.Judging;

namespace Crawlstone.Engine.Features.Fetching.Http;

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

    /// <summary>Whether the page makes room within five seconds for another one.</summary>
    public static bool LeadsOn(string content, Uri start, Uri page) =>
        TargetIn(content) is { } target
        && Uri.TryCreate(start, target, out var url)
        && IsWeb(url)
        && !IsSame(url, page);

    /// <summary>
    /// Whether the page makes room at once, before anybody can read it, for another one or for itself. A place within
    /// it brings no page, nor does an app's own scheme.
    /// </summary>
    public static bool LeavesAtOnce(string content, Uri start, Uri page)
    {
        if (SecondsIn(content.AsSpan().Trim()) is not 0) return false;
        if (TargetIn(content) is not { } target) return true;

        return Uri.TryCreate(start, target, out var url)
            && IsWeb(url)
            && (url.Fragment.Length == 0 || !IsSame(url, page));
    }

    // A page may refresh to an app's own scheme, which a browser without the app ignores
    private static bool IsWeb(Uri url) => url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps;

    // Whether a request for the one is a request for the other
    private static bool IsSame(Uri one, Uri other) =>
        Uri.Compare(one, other, UriComponents.HttpRequestUrl, UriFormat.UriEscaped, StringComparison.Ordinal) == 0;

    // `0; url=/next` in all the spellings browsers take, read by hand since a hostile one stalls a regular expression
    private static string? TargetOf(ReadOnlySpan<char> content)
    {
        if (SecondsIn(content) is not <= LongestSeconds) return null;

        var target = content.TrimStart(".0123456789").TrimStart("; ,\t\r\n");
        if (target.StartsWith(Url, StringComparison.OrdinalIgnoreCase) && target[Url.Length..].TrimStart() is ['=', ..])
            target = target[Url.Length..].TrimStart()[1..];

        target = target.Trim().Trim("\"'");

        return target.IsEmpty
            ? null
            : target.ToString();
    }

    // Without their fraction, as a browser counts them; null for no number and for one too long to wait for
    private static int? SecondsIn(ReadOnlySpan<char> content)
    {
        var end = content.IndexOfAnyExceptInRange('0', '9');
        var digits = end < 0 ? content : content[..end];

        return int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)
            ? seconds
            : null;
    }
}
