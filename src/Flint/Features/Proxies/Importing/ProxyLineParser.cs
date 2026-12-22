using System.Globalization;
using System.Text.RegularExpressions;

namespace Flint.Features.Proxies.Importing;

/// <summary>Reads one line of a list. A problem never quotes the line.</summary>
internal static partial class ProxyLineParser
{
    private const string Unknown = "Write it as host:port or host:port:user:password.";

    private static readonly char[] Separators = ['\t', ';', ',', ' '];

    public static (ProxyDetails? Proxy, string? Problem) Parse(string line, ProxyScheme scheme)
    {
        var parts = line.Split("://", 2);
        var isUrl = parts.Length == 2 && Scheme().IsMatch(parts[0]);
        if (!isUrl) return ResultOf(Read(line), scheme);

        var rest = parts[1].TrimEnd('/');

        return parts[0].ToLowerInvariant() switch
        {
            "http" => ResultOf(ReadUrl(rest), ProxyScheme.Http),
            "https" => ResultOf(ReadUrl(rest), ProxyScheme.Https),
            "socks5" or "socks5h" => ResultOf(ReadUrl(rest), ProxyScheme.Socks5),
            _ => (null, "The scheme must be http, https or socks5.")
        };
    }

    private static (ProxyDetails? Proxy, string? Problem) ResultOf(Fields? fields, ProxyScheme scheme)
    {
        if (fields is null) return (null, Unknown);

        var proxy = new ProxyDetails(scheme, fields.Host, fields.Port)
        {
            User = fields.User,
            Password = fields.Password
        };

        return (proxy, null);
    }

    // Only in a URL is a special character of a password written as its code
    private static Fields? ReadUrl(string text) =>
        text.Contains('@') && Read(text) is { } fields
            ? fields with { User = Decoded(fields.User), Password = Decoded(fields.Password) }
            : Read(text);

    private static string? Decoded(string? text) => text is null ? null : Uri.UnescapeDataString(text);

    private static Fields? Read(string text)
    {
        if (text.Contains('@') && ReadAroundAt(text) is { } around) return around;
        if (ReadHostFirst(text) is { HasLikelyHost: true } first) return first;

        // A name without a dot is a host only when nothing else in the line looks like one
        return ReadHostLast(text) is { HasLikelyHost: true } last
            ? last
            : ReadHostFirst(text) ?? ReadSeparated(text);
    }

    // The last @ divides, since a password may hold more of them
    private static Fields? ReadAroundAt(string text)
    {
        var last = text.LastIndexOf('@');
        if (Endpoint(text[(last + 1)..]) is { } after) return WithLogin(after, text[..last]);

        var first = text.IndexOf('@', StringComparison.Ordinal);
        return Endpoint(text[..first]) is { } before
            ? WithLogin(before, text[(first + 1)..])
            : null;
    }

    private static Fields? ReadHostFirst(string text)
    {
        var match = HostFirst().Match(text);
        if (!match.Success || Endpoint(match.Groups["endpoint"].Value) is not { } endpoint) return null;

        return match.Groups["login"].Success
            ? WithLogin(endpoint, match.Groups["login"].Value)
            : endpoint;
    }

    private static Fields? ReadHostLast(string text)
    {
        var match = HostLast().Match(text);

        return match.Success && Endpoint(match.Groups["endpoint"].Value) is { } endpoint
            ? WithLogin(endpoint, match.Groups["login"].Value)
            : null;
    }

    private static Fields? ReadSeparated(string text)
    {
        var separator = Separators.FirstOrDefault(text.Contains);
        if (separator == default) return null;

        var fields = text
            .Split(separator, 4, StringSplitOptions.TrimEntries)
            .Select(field => field.Trim('"'))
            .ToArray();

        // Also host:port, user, password
        if (Endpoint(fields[0]) is { } endpoint)
            return endpoint with { User = ValueAt(fields, 1), Password = ValueAt(fields, 2) };

        return Endpoint($"{fields[0]}:{fields[1]}") is { } divided
            ? divided with { User = ValueAt(fields, 2), Password = ValueAt(fields, 3) }
            : null;
    }

    private static string? ValueAt(string[] fields, int index) => index < fields.Length ? fields[index] : null;

    private static Fields WithLogin(Fields endpoint, string login)
    {
        var colon = login.IndexOf(':', StringComparison.Ordinal);

        return colon < 0
            ? endpoint with { User = login }
            : endpoint with { User = login[..colon], Password = login[(colon + 1)..] };
    }

    private static Fields? Endpoint(string text)
    {
        var match = HostAndPort().Match(text);

        return match.Success
            && int.TryParse(match.Groups["port"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var port)
                ? new Fields(match.Groups["host"].Value, port, null, null)
                : null;
    }

    [GeneratedRegex("^[A-Za-z][A-Za-z0-9+.-]*$")]
    private static partial Regex Scheme();

    [GeneratedRegex(@"^(?<host>\[[^\]]+\]|[^:\[\]\s,;@]+):(?<port>\d{1,5})$")]
    private static partial Regex HostAndPort();

    [GeneratedRegex(@"^(?<endpoint>(\[[^\]]+\]|[^:\[\]]+):\d{1,5})(:(?<login>.*))?$")]
    private static partial Regex HostFirst();

    [GeneratedRegex(@"^(?<login>.+):(?<endpoint>(\[[^\]]+\]|[^:\[\]]+):\d{1,5})$")]
    private static partial Regex HostLast();

    private sealed record Fields(string Host, int Port, string? User, string? Password)
    {
        public bool HasLikelyHost => Host.Contains('.') || Host[0] == '[';
    }
}
