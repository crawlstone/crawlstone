using System.Text.RegularExpressions;
using Crawlstone.Engine.Infrastructure.Urls;

namespace Crawlstone.Engine.Activity.Log;

// What the request log keeps of a text from outside: no secrets, no end of storage
internal static partial class LoggedText
{
    private const int MaxLength = 4_096;

    // The longest name DNS knows; the index of the host refuses an entry with a much longer one
    private const int MaxHostLength = 253;

    private const string Redacted = "redacted";

    // What stands behind the `//` of others may be a secret itself
    private static readonly string[] HostSchemes =
        [Uri.UriSchemeFtp, Uri.UriSchemeFtps, Uri.UriSchemeWs, Uri.UriSchemeWss];

    // The URL with its query, but no user info and no value of a parameter named like a secret
    public static string? Of(Uri url)
    {
        if (!url.IsAbsoluteUri || !url.HasReadableHost) return null;

        // Of a refused one no more than its host, since a secret isn't found where there may be no query
        var isWeb = url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps;
        if (!isWeb && !HostSchemes.Contains(url.Scheme)) return null;

        var port = url.IsDefaultPort ? "" : $":{url.Port}";
        var path = isWeb ? url.PathAndQuery : "/";

        return Of($"{url.Scheme}://{FullHostOf(url)}{port}{path}");
    }

    public static string? HostOf(Uri url) =>
        FullHostOf(url) is { Length: > MaxHostLength } host
            ? host[..MaxHostLength]
            : FullHostOf(url);

    private static string? FullHostOf(Uri url) =>
        url switch
        {
            { IsAbsoluteUri: false } or { Host.Length: 0 } or { HasReadableHost: false } => null,
            { HostNameType: UriHostNameType.IPv6 } => url.Host,
            _ => url.IdnHost.ToLowerInvariant()
        };

    // Postgres refuses the null character in JSON, and with it every record of the same write
    public static string Of(string text)
    {
        var redacted = WithoutSecrets(text).Replace("\0", "", StringComparison.Ordinal);

        return redacted.Length > MaxLength
            ? redacted[..MaxLength] + "…"
            : redacted;
    }

    // The text without file tokens, and without the secrets of any URL in it, also within JSON
    public static string WithoutSecrets(string text)
    {
        var withoutUserInfo = UserInfo().Replace(FileTokens.Redact(text), "");

        return SecretParameter().Replace(withoutUserInfo, Redacted);
    }

    [GeneratedRegex(@"(?<=://)[^/?#\s""\\]*@")]
    private static partial Regex UserInfo();

    // `token`, `api_key`, `X-Amz-Signature` and the like, up to the next parameter; JSON writes `&` as \u0026
    [GeneratedRegex(
        @"(?<=([?&]|\\u0026)([^=&#""\s\\]*[-_.])?(access|refresh|id)?"
        + @"(token|key|apikey|secret|password|passwd|pwd|signature|sig|auth|authorization|credential|credentials"
        + @"|jwt|session|sessionid)=)[^&#""\s\\]+",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SecretParameter();
}
