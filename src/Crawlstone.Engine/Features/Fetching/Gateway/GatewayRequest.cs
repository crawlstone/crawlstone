using System.Globalization;
using System.Text.RegularExpressions;

namespace Crawlstone.Engine.Features.Fetching.Gateway;

/// <summary>What Chrome asks its proxy for: a tunnel, or a plain http request to pass on.</summary>
internal sealed partial record GatewayRequest(
    string Method,
    Uri Target,
    IReadOnlyList<KeyValuePair<string, string>> Headers)
{
    private const string Connect = "CONNECT";

    // They are between Chrome and the gateway. A tunnel carries every upgrade, so none is asked for here.
    private static readonly HashSet<string> HopByHop =
        new(
            [
                "Connection", "Keep-Alive", "Proxy-Connection", "Proxy-Authorization", "Proxy-Authenticate", "TE",
                "Trailer", "Upgrade", "Host"
            ],
            StringComparer.OrdinalIgnoreCase);

    public bool IsTunnel => Method == Connect;

    /// <summary>Whether a second time does no harm.</summary>
    public bool IsRepeatable => Method is "GET" or "HEAD";

    public string? Authorization => HeaderOrNull("Proxy-Authorization");

    /// <summary>The length of the body, or null for one whose end the gateway couldn't tell.</summary>
    public long? BodyLength
    {
        get
        {
            if (HeaderOrNull("Transfer-Encoding") is not null) return null;
            if (Headers.Count(header => IsNamed(header, "Content-Length")) > 1) return null;
            if (HeaderOrNull("Content-Length") is not { } length) return 0;

            return long.TryParse(length, NumberStyles.None, CultureInfo.InvariantCulture, out var bytes)
                ? bytes
                : null;
        }
    }

    /// <summary>Reads a request head; null when it is none a proxy is asked with.</summary>
    public static GatewayRequest? Parse(string head)
    {
        var lines = head.Split("\r\n");
        if (lines[0].Split(' ') is not [var method, var address, "HTTP/1.1" or "HTTP/1.0"]) return null;
        if (TargetOf(method, address) is not { } target) return null;

        return HeaderLines.Parse(lines.Skip(1)) is { } headers
            ? new GatewayRequest(method, target, headers)
            : null;
    }

    /// <summary>The head the site gets: its own path, its own name, and one request per connection.</summary>
    public string ToSiteHead()
    {
        var headers = Headers.Where(header => !HopByHop.Contains(header.Key));

        return HeaderLines.Write(
            $"{Method} {Target.PathAndQuery} HTTP/1.1",
            [new("Host", Target.Authority), .. headers, new("Connection", "close")]);
    }

    private static Uri? TargetOf(string method, string address)
    {
        if (method == Connect && !HostAndPort().IsMatch(address)) return null;

        var url = method == Connect
            ? $"{Uri.UriSchemeHttp}://{address}"
            : address;

        return Uri.TryCreate(url, UriKind.Absolute, out var target) && target.Scheme == Uri.UriSchemeHttp
            ? target
            : null;
    }

    private string? HeaderOrNull(string name) =>
        Headers
            .Where(header => IsNamed(header, name))
            .Select(header => header.Value)
            .FirstOrDefault();

    private static bool IsNamed(KeyValuePair<string, string> header, string name) =>
        header.Key.Equals(name, StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex(@"^(\[[0-9a-fA-F:.]+\]|[^:/?#@\[\]\s]+):\d{1,5}$")]
    private static partial Regex HostAndPort();
}
