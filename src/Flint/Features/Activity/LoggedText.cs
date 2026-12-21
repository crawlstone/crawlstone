using System.Text.RegularExpressions;

namespace Flint.Features.Activity;

/// <summary>What the request log keeps of a text from outside: no secrets, no end of storage.</summary>
internal static partial class LoggedText
{
    private const int MaxLength = 4_096;

    private const string Redacted = "redacted";

    /// <summary>The URL with its query, but no user info and no value of a parameter named like a secret.</summary>
    public static string? Of(Uri url)
    {
        var isWeb = url.IsAbsoluteUri && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps);
        if (!isWeb) return null;

        var port = url.IsDefaultPort ? "" : $":{url.Port}";
        var written = $"{url.Scheme}://{HostOf(url)}{port}{url.PathAndQuery}";

        return Of(SecretParameter().Replace(written, Redacted));
    }

    public static string? HostOf(Uri url) =>
        url switch
        {
            { IsAbsoluteUri: false } or { Host.Length: 0 } => null,
            { HostNameType: UriHostNameType.IPv6 } => url.Host,
            _ => url.IdnHost.ToLowerInvariant()
        };

    // Postgres refuses the null character in JSON, and with it every record of the same write
    public static string Of(string text)
    {
        var redacted = FileTokens.Redact(text).Replace("\0", "", StringComparison.Ordinal);

        return redacted.Length > MaxLength
            ? redacted[..MaxLength] + "…"
            : redacted;
    }

    // `token`, `api_key`, `X-Amz-Signature` and the like, up to the next parameter
    [GeneratedRegex(
        @"(?<=[?&]([^=&#]*[-_.])?(access|refresh|id)?(token|key|apikey|secret|password|passwd|pwd|signature|sig|auth"
        + @"|authorization|credential|credentials|jwt|session|sessionid)=)[^&#]+",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SecretParameter();
}
