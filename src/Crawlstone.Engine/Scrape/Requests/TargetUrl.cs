using System.Text.RegularExpressions;
using Crawlstone.Engine.Infrastructure.Urls;

namespace Crawlstone.Engine.Scrape.Requests;

/// <summary>
/// The URL of a request as callers write it: without its scheme, or with a fragment no server sees.
/// </summary>
public static partial class TargetUrl
{
    /// <summary>
    /// Adds a missing <c>https://</c> and drops the fragment, except one an app routes by (<c>#!</c> and <c>#/</c>).
    /// What is no web address stays as it is.
    /// </summary>
    public static Uri Complete(Uri url)
    {
        var text = url.OriginalString.Trim();
        var isBare = BareHost().IsMatch(text) && !Scheme().IsMatch(text);
        if (isBare && Uri.TryCreate($"https://{text.TrimStart('/')}", UriKind.Absolute, out var completed))
            url = completed;

        return IsWeb(url) && !IsRoute(url.Fragment)
            ? new Uri(url.GetLeftPart(UriPartial.Query))
            : url;
    }

    public static bool IsWeb(Uri url) =>
        url.IsAbsoluteUri
        && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps)
        && url.HasReadableHost;

    private static bool IsRoute(string fragment) =>
        fragment.StartsWith("#!", StringComparison.Ordinal) || fragment.StartsWith("#/", StringComparison.Ordinal);

    // `shop.test:8080/a` has a port where another URL has the end of its scheme
    [GeneratedRegex(@"^[a-z][a-z0-9+.-]*:(?!\d+([/?#]|$))", RegexOptions.IgnoreCase)]
    private static partial Regex Scheme();

    // Also `//host/path`, while `/path` names no host
    [GeneratedRegex(@"^(//)?[^/?#\\]")]
    private static partial Regex BareHost();
}
