using System.Globalization;
using Crawlstone.Engine.Fetch.Options;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Fetch.Http;

// The headers of a navigation in the order Chrome sends them, the caller's own over them
internal sealed class RequestHeaders(IOptionsMonitor<FetchingOptions> options)
{
    private const string UserAgent = "User-Agent";

    private const string Cookie = "Cookie";

    private const string AcceptLanguage = "Accept-Language";

    private const string PageTypes =
        "text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,image/apng,*/*;q=0.8,"
        + "application/signed-exchange;v=b3;q=0.7";

    // What the handler can decode; the caller's own list could name something it can't
    private const string Encodings = "gzip, deflate, br, zstd";

    // Any other header of the caller may hold a key meant for one site only
    private static readonly HashSet<string> Harmless =
        new(["Accept", AcceptLanguage, UserAgent], StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> OfBrowser =
        new([Cookie, AcceptLanguage, UserAgent], StringComparer.OrdinalIgnoreCase);

    // With one of them Chrome sends the request not at all, and the page never comes
    private static readonly HashSet<string> RefusedByBrowser =
        new(["Cookie2", "Set-Cookie"], StringComparer.OrdinalIgnoreCase);

    // They describe the connection and its body, which are Crawlstone's
    private static readonly HashSet<string> Reserved =
        new(
            [
                "Host", "Connection", "Keep-Alive", "Content-Length", "Transfer-Encoding", "TE", "Trailer", "Upgrade",
                "Expect", "Accept-Encoding"
            ],
            StringComparer.OrdinalIgnoreCase);

    // What of the caller's headers another origin than the one they were meant for may see
    public static IReadOnlyDictionary<string, string> ForStrangers(IReadOnlyDictionary<string, string> headers) =>
        headers
            .Where(header => Harmless.Contains(header.Key))
            .ToDictionary(StringComparer.OrdinalIgnoreCase);

    // Without what Chrome refuses, and what it sends itself: cookies from its jar, user agent and languages everywhere
    public static IReadOnlyDictionary<string, string> ForBrowser(IReadOnlyDictionary<string, string> headers) =>
        headers
            .Where(IsSendable)
            .Where(header => !OfBrowser.Contains(header.Key) && !RefusedByBrowser.Contains(header.Key))
            .ToDictionary(StringComparer.OrdinalIgnoreCase);

    // The caller's headers for a file a page led to, with the cookies the page had for it
    public static IReadOnlyDictionary<string, string> ForDownload(FetchRequest request, Uri file, string? cookies)
    {
        var kept = Origins.KeepsHeaders(request.Url, file)
            ? request.Headers
            : ForStrangers(request.Headers);

        var headers = kept
            .Where(header => !header.Key.Equals(Cookie, StringComparison.OrdinalIgnoreCase))
            .ToDictionary(StringComparer.OrdinalIgnoreCase);

        if (cookies is not null) headers[Cookie] = cookies;
        return headers;
    }

    // The caller's user agent or that of the settings; null for Crawlstone's own
    public string? UserAgentOf(IReadOnlyDictionary<string, string> headers)
    {
        var chosen = ValueOf(headers, UserAgent) ?? options.CurrentValue.UserAgent;

        return chosen.Length > 0
            ? chosen
            : null;
    }

    // The caller's languages, by header or by list, or those of the settings
    public string LanguagesOf(IReadOnlyDictionary<string, string> headers, IReadOnlyList<string> languages) =>
        ValueOf(headers, AcceptLanguage) ?? LanguagesOf(languages);

    public void Apply(HttpRequestMessage message, HttpVisit visit)
    {
        var own = OwnHeaders(visit);
        var remaining = visit.Headers
            .Where(IsSendable)
            .ToDictionary(StringComparer.OrdinalIgnoreCase);

        foreach (var (name, value) in own)
        {
            message.Headers.TryAddWithoutValidation(name, remaining.Remove(name, out var chosen) ? chosen : value);
        }

        foreach (var (name, value) in remaining)
        {
            message.Headers.TryAddWithoutValidation(name, value);
        }
    }

    private List<KeyValuePair<string, string>> OwnHeaders(HttpVisit visit)
    {
        var isSecure = visit.Url.Scheme == Uri.UriSchemeHttps;
        var chosenAgent = UserAgentOf(visit.Headers);
        var headers = new List<KeyValuePair<string, string>>();

        // Hints that name another browser than the user agent give a client away
        if (isSecure && chosenAgent is null) headers.AddRange(ClientHints());

        headers.Add(new("Upgrade-Insecure-Requests", "1"));
        headers.Add(new(UserAgent, chosenAgent ?? ChromeIdentity.UserAgent));
        headers.Add(new("Accept", PageTypes));

        // Chrome sends these to secure origins only
        if (isSecure) headers.AddRange(NavigationHints());

        headers.Add(new("Accept-Encoding", Encodings));
        headers.Add(new(AcceptLanguage, LanguagesOf(visit.Languages)));

        return headers;
    }

    private static IEnumerable<KeyValuePair<string, string>> ClientHints() =>
    [
        new("sec-ch-ua", ChromeIdentity.Brands),
        new("sec-ch-ua-mobile", "?0"),
        new("sec-ch-ua-platform", ChromeIdentity.Platform)
    ];

    private static IEnumerable<KeyValuePair<string, string>> NavigationHints() =>
    [
        new("Sec-Fetch-Site", "none"),
        new("Sec-Fetch-Mode", "navigate"),
        new("Sec-Fetch-User", "?1"),
        new("Sec-Fetch-Dest", "document")
    ];

    private string LanguagesOf(IReadOnlyList<string> languages)
    {
        if (languages.Count == 0) return options.CurrentValue.AcceptLanguage;

        var weighted = languages
            .Where(language => !HasControlCharacter(language))
            .Select(Weighted);

        return string.Join(',', weighted);
    }

    // The first one plain, then q=0.9 down to q=0.1
    private static string Weighted(string language, int index) =>
        index == 0
            ? language
            : string.Create(CultureInfo.InvariantCulture, $"{language};q=0.{Math.Max(10 - index, 1)}");

    private static string? ValueOf(IReadOnlyDictionary<string, string> headers, string name) =>
        headers
            .Where(header => header.Key.Equals(name, StringComparison.OrdinalIgnoreCase))
            .Select(header => header.Value)
            .FirstOrDefault(value => !HasControlCharacter(value));

    private static bool IsSendable(KeyValuePair<string, string> header)
    {
        if (HasControlCharacter(header.Value))
            throw new CrawlstoneException(new CrawlstoneError(
                ErrorCode.InvalidRequest, $"The header {header.Key} holds a line break or another control character"));

        return !Reserved.Contains(header.Key)
            && !header.Key.StartsWith("Proxy-", StringComparison.OrdinalIgnoreCase);
    }

    // A line break would start a header, or a request, of its own
    private static bool HasControlCharacter(string value) =>
        value.Any(character => char.IsControl(character) && character != '\t');
}
