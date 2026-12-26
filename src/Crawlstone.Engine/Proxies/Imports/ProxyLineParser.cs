using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using Crawlstone.Engine.Proxies.ValueObjects;

namespace Crawlstone.Engine.Proxies.Imports;

// Reads one line of a list. A problem never quotes the line, which can hold a password
internal static partial class ProxyLineParser
{
    private static readonly char[] Separators = ['\t', ';', ',', ' '];

    public static (ProxyDetails? Proxy, string? Problem) Parse(string line, ProxyScheme scheme)
    {
        var parts = line.Split("://", 2);
        var isUrl = parts.Length == 2 && Scheme().IsMatch(parts[0]);
        if (!isUrl) return ResultOf(ReadLine(line), scheme);

        var rest = parts[1].TrimEnd('/');
        var reading = rest.Contains('@')
            ? ReadUrl(rest)
            : ReadLine(rest);

        return parts[0].ToLowerInvariant() switch
        {
            "http" => ResultOf(reading, ProxyScheme.Http),
            "https" => ResultOf(reading, ProxyScheme.Https),
            "socks5" or "socks5h" => ResultOf(reading, ProxyScheme.Socks5),
            _ => (null, "The scheme must be http, https or socks5.")
        };
    }

    private static (ProxyDetails? Proxy, string? Problem) ResultOf(
        (Fields? Fields, bool IsAmbiguous) reading, ProxyScheme scheme)
    {
        if (reading.Fields is not { } fields) return (null, ProblemOf(reading.IsAmbiguous, scheme));

        var proxy = new ProxyDetails(scheme, fields.Host, fields.Port)
        {
            User = fields.User,
            Password = fields.Password
        };

        return (proxy, null);
    }

    // Names the form that a password of digits can't upset, with the scheme the line would have had
    private static string ProblemOf(bool isAmbiguous, ProxyScheme scheme)
    {
        var form = $"{scheme.ToString().ToLowerInvariant()}://user:password@host:port";

        return isAmbiguous
            ? $"The address and the login can't be told apart. Write it as {form} or add this proxy by itself."
            : $"Write it as host:port or {form}.";
    }

    // A password of digits reads like a port, and a port is stored and shown in clear: better no proxy than that one
    private static (Fields? Fields, bool IsAmbiguous) ReadLine(string text)
    {
        var readings = ReadingsOf(text);
        if (readings.Count == 0) return (null, false);

        var certain = readings.FirstOrDefault(
            reading => readings.All(other => other == reading || other.YieldsTo(reading)));

        return certain is { MayMissItsPort: false }
            ? (certain, false)
            : (null, true);
    }

    // Behind a scheme the address follows the last @, and a special character of a password is written as its code
    private static (Fields? Fields, bool IsAmbiguous) ReadUrl(string text)
    {
        if (ReadBehindAt(text) is not { } fields) return (null, false);

        return IsLoginLikeAnAddress(text[..text.LastIndexOf('@')], fields)
            ? (null, true)
            : (fields.Decoded(), false);
    }

    // Some write `http://host:port@user:password`, where a password would become the port
    private static bool IsLoginLikeAnAddress(string login, Fields fields) =>
        ReadingsOf(login).Any(other => other.User is not null && login.StartsWith(other.Host, StringComparison.Ordinal))
        || (fields.IsUserLikelier && (fields.Password is null || Port().IsMatch(fields.Password)));

    private static IReadOnlyList<Fields> ReadingsOf(string text)
    {
        Fields?[] readings =
        [
            ReadBehindAt(text),
            ReadBeforeAt(text),
            ReadHostFirst(text),
            ReadHostLast(text),
            .. ReadSeparated(text)
        ];

        return [.. readings.OfType<Fields>().Distinct()];
    }

    // The last @ divides, since a password may hold more of them
    private static Fields? ReadBehindAt(string text)
    {
        var at = text.LastIndexOf('@');

        return at < 0
            ? null
            : Endpoint(text[(at + 1)..])?.WithLogin(text[..at]);
    }

    private static Fields? ReadBeforeAt(string text)
    {
        var at = text.IndexOf('@', StringComparison.Ordinal);

        return at < 0
            ? null
            : Endpoint(text[..at])?.WithLogin(text[(at + 1)..]);
    }

    private static Fields? ReadHostFirst(string text)
    {
        var match = HostFirst().Match(text);
        if (!match.Success || Endpoint(match.Groups["endpoint"].Value) is not { } endpoint) return null;

        return match.Groups["login"].Success
            ? endpoint.WithLogin(match.Groups["login"].Value)
            : endpoint;
    }

    private static Fields? ReadHostLast(string text)
    {
        var match = HostLast().Match(text);

        return match.Success
            ? Endpoint(match.Groups["endpoint"].Value)?.WithLogin(match.Groups["login"].Value)
            : null;
    }

    // The address in one field or in two, before the login or behind it
    private static IEnumerable<Fields?> ReadSeparated(string text)
    {
        var separator = Separators.FirstOrDefault(text.Contains);
        if (separator == default) return [];

        // The last field of a login may hold the separator
        var joined = Split(3);
        var divided = Split(4);

        var first = Endpoint(joined[0])?.WithLogin(joined[1..])
            ?? Endpoint($"{divided[0]}:{divided[1]}")?.WithLogin(divided[2..]);

        var last = Endpoint(joined[^1])?.WithLogin(joined[..^1])
            ?? Endpoint($"{divided[^2]}:{divided[^1]}")?.WithLogin(divided[..^2]);

        // Alone, any sentence that ends in a number would read like that
        return first is null && last is { IsHostPlain: true }
            ? []
            : [first, last];

        string[] Split(int count) =>
        [
            .. text
                .Split(separator, count, StringSplitOptions.TrimEntries)
                .Select(field => field.Trim('"'))
        ];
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

    [GeneratedRegex(@"^\d{1,5}$")]
    private static partial Regex Port();

    [GeneratedRegex(@"^(?<host>\[[^\]]+\]|[^:\[\]\s,;@]+):(?<port>\d{1,5})$")]
    private static partial Regex HostAndPort();

    [GeneratedRegex(@"^(?<endpoint>(\[[^\]]+\]|[^:\[\]]+):\d{1,5})(:(?<login>.*))?$")]
    private static partial Regex HostFirst();

    [GeneratedRegex(@"^(?<login>.+):(?<endpoint>(\[[^\]]+\]|[^:\[\]]+):\d{1,5})$")]
    private static partial Regex HostLast();

    private sealed record Fields(string Host, int Port, string? User, string? Password)
    {
        public bool IsHostPlain => LikenessOf(Host) == 0;

        public bool IsUserLikelier => User is not null && LikenessOf(User) > LikenessOf(Host);

        // An IP address is the host and no user, and a number too high for a port is none
        public bool YieldsTo(Fields other)
        {
            // It may be a host whose port is mistyped, and then the password of its user would become the port
            if (!IsHostPlain) return false;

            return HasForUser(other) || (IsPortTooHigh && !other.IsHostPlain && IsLoginOf(other));
        }

        private bool IsPortTooHigh => Port > IPEndPoint.MaxPort;

        // With brackets an address has colons of its own, at which the login was divided
        private bool HasForUser(Fields other) =>
            IsIp(other.Host) && $"{User}:{Password}:".StartsWith($"{other.Host}:", StringComparison.Ordinal);

        // Nothing but host and port, or the line may hold more than a user and a number
        private bool IsLoginOf(Fields other) =>
            other.User == Host && other.Password == Port.ToString(CultureInfo.InvariantCulture);

        // Then the login reads like the address and the other way round; only an IP address is no user for certain
        public bool MayMissItsPort =>
            User is { Length: > 0 } && !IsIp(Host) && (Password is null || IsUserLikelier || IsLoginAnAddress);

        // A dotted name and a number, such as a host whose port is too high to be read as one
        private bool IsLoginAnAddress => LikenessOf(User!) > 0 && Password!.All(char.IsAsciiDigit);

        public Fields WithLogin(string[] login) =>
            login switch
            {
                [] => this,
                [var both] => WithLogin(both),
                [var user, var password, ..] => this with { User = user, Password = password }
            };

        public Fields WithLogin(string login)
        {
            var colon = login.IndexOf(':', StringComparison.Ordinal);

            return colon < 0
                ? this with { User = login }
                : this with { User = login[..colon], Password = login[(colon + 1)..] };
        }

        public Fields Decoded() =>
            this with
            {
                User = Decoded(User),
                Password = Decoded(Password)
            };

        private static string? Decoded(string? text) => text is null ? null : Uri.UnescapeDataString(text);

        // How much it looks like the address of a proxy rather than like a user
        private static int LikenessOf(string text)
        {
            if (IsIp(text)) return 2;

            return text.Contains('.')
                ? 1
                : 0;
        }

        // In full, since `12.34` counts as one too
        private static bool IsIp(string text) =>
            text.StartsWith('[')
                ? IPAddress.TryParse(text, out _)
                : text.Count(character => character == '.') == 3 && IPAddress.TryParse(text, out _);
    }
}
