using System.Globalization;
using Flint.Infrastructure.Errors;
using Microsoft.Extensions.Options;

namespace Flint.Features.Fetching.Http;

/// <summary>The headers of a navigation in the order Chrome sends them, the caller's own over them.</summary>
internal sealed class RequestHeaders(IOptionsMonitor<FetchingOptions> options)
{
    private const string UserAgent = "User-Agent";

    private const string PageTypes =
        "text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,image/apng,*/*;q=0.8,"
        + "application/signed-exchange;v=b3;q=0.7";

    // What the handler can decode; the caller's own list could name something it can't
    private const string Encodings = "gzip, deflate, br, zstd";

    // Any other header of the caller may hold a key meant for one site only
    private static readonly HashSet<string> Harmless =
        new(["Accept", "Accept-Language", UserAgent], StringComparer.OrdinalIgnoreCase);

    // They describe the connection and its body, which are Flint's
    private static readonly HashSet<string> Reserved =
        new(
            [
                "Host", "Connection", "Keep-Alive", "Content-Length", "Transfer-Encoding", "TE", "Trailer", "Upgrade",
                "Expect", "Accept-Encoding"
            ],
            StringComparer.OrdinalIgnoreCase);

    /// <summary>What of the caller's headers another origin than the one they were meant for may see.</summary>
    public static IReadOnlyDictionary<string, string> ForStrangers(IReadOnlyDictionary<string, string> headers) =>
        headers
            .Where(header => Harmless.Contains(header.Key))
            .ToDictionary(StringComparer.OrdinalIgnoreCase);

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
        var isOwnAgent = options.CurrentValue.UserAgent.Length > 0 || visit.Headers.Keys.Any(IsUserAgent);
        var headers = new List<KeyValuePair<string, string>>();

        // Hints that name another browser than the user agent give a client away
        if (isSecure && !isOwnAgent) headers.AddRange(ClientHints());

        headers.Add(new("Upgrade-Insecure-Requests", "1"));
        headers.Add(new(UserAgent, isOwnAgent ? options.CurrentValue.UserAgent : ChromeIdentity.UserAgent));
        headers.Add(new("Accept", PageTypes));

        // Chrome sends these to secure origins only
        if (isSecure) headers.AddRange(NavigationHints());

        headers.Add(new("Accept-Encoding", Encodings));
        headers.Add(new("Accept-Language", LanguagesOf(visit)));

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

    private string LanguagesOf(HttpVisit visit)
    {
        if (visit.Languages.Count == 0) return options.CurrentValue.AcceptLanguage;

        var weighted = visit.Languages
            .Where(language => !HasControlCharacter(language))
            .Select(Weighted);

        return string.Join(',', weighted);
    }

    // The first one plain, then q=0.9 down to q=0.1
    private static string Weighted(string language, int index) =>
        index == 0
            ? language
            : string.Create(CultureInfo.InvariantCulture, $"{language};q=0.{Math.Max(10 - index, 1)}");

    private static bool IsUserAgent(string name) => name.Equals(UserAgent, StringComparison.OrdinalIgnoreCase);

    private static bool IsSendable(KeyValuePair<string, string> header)
    {
        if (HasControlCharacter(header.Value))
            throw new FlintException(new FlintError(
                ErrorCode.InvalidRequest, $"The header {header.Key} holds a line break or another control character"));

        return !Reserved.Contains(header.Key)
            && !header.Key.StartsWith("Proxy-", StringComparison.OrdinalIgnoreCase);
    }

    // A line break would start a header, or a request, of its own
    private static bool HasControlCharacter(string value) =>
        value.Any(character => char.IsControl(character) && character != '\t');
}
