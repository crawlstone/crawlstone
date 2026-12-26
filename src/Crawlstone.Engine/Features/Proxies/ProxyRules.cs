using System.Globalization;
using System.Text;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Proxies;

/// <summary>
/// Checks and normalizes the fields of a proxy; a problem never repeats what was entered.
/// </summary>
public static class ProxyRules
{
    public const int MaxLabelLength = 100;

    public const int MaxNoteLength = 1_000;

    // What SOCKS5 has room for
    private const int MaxCredentialBytes = 255;

    private static readonly IdnMapping Idn = new();

    /// <summary>
    /// The same proxy the way it is stored: trimmed, the host in lower case, nothing empty.
    /// </summary>
    public static ProxyDetails Normalize(ProxyDetails proxy) =>
        proxy with
        {
            Host = HostOf(proxy.Host),
            User = TextOrNull(proxy.User),
            Password = string.IsNullOrEmpty(proxy.Password) ? null : proxy.Password,
            Label = TextOrNull(proxy.Label),
            Country = TextOrNull(proxy.Country)?.ToUpperInvariant(),
            Note = TextOrNull(proxy.Note)
        };

    /// <summary>
    /// Throws an <c>invalid_request</c> that names every field with a problem.
    /// </summary>
    public static void Check(ProxyDetails proxy)
    {
        var problems = ProblemsOf(proxy);
        if (problems.Count > 0) throw Refusal(problems);
    }

    public static IReadOnlyDictionary<string, string> ProblemsOf(ProxyDetails proxy)
    {
        var checks = new (string Field, string? Problem)[]
        {
            ("host", HostProblemOf(proxy.Host)),
            ("port", proxy.Port is < 1 or > 65_535 ? "The port must be between 1 and 65535." : null),
            ("user", UserProblemOf(proxy)),
            ("password", CredentialProblemOf(proxy.Password, "password")),
            ("label", LengthProblemOf(proxy.Label, "name", MaxLabelLength)),
            ("country", CountryProblemOf(proxy.Country)),
            ("note", LengthProblemOf(proxy.Note, "note", MaxNoteLength))
        };

        return checks
            .Where(check => check.Problem is not null)
            .ToDictionary(check => check.Field, check => check.Problem!);
    }

    public static CrawlstoneException AlreadyThere() =>
        Refusal(new Dictionary<string, string>
        {
            ["host"] = "There is a proxy with this host, port and user already."
        });

    public static CrawlstoneException PasswordMissing() =>
        Refusal(new Dictionary<string, string>
        {
            ["password"] = "Enter the password again, since the proxy or its user is another one now."
        });

    private static CrawlstoneException Refusal(IReadOnlyDictionary<string, string> problems) =>
        new(new CrawlstoneError(ErrorCode.InvalidRequest, problems.Values.First())
        {
            Details = problems.ToDictionary(problem => problem.Key, problem => new[] { problem.Value })
        });

    private static string HostOf(string host)
    {
        var name = host.Trim().TrimStart('[').TrimEnd(']').ToLowerInvariant();
        if (name.All(char.IsAscii)) return name;

        try
        {
            return Idn.GetAscii(name);
        }
        catch (ArgumentException)
        {
            return name;
        }
    }

    private static string? TextOrNull(string? text) =>
        string.IsNullOrWhiteSpace(text)
            ? null
            : text.Trim();

    private static string? HostProblemOf(string host) =>
        Uri.CheckHostName(host) is UriHostNameType.Dns or UriHostNameType.IPv4 or UriHostNameType.IPv6
            && host.All(char.IsAscii)
            ? null
            : "The host must be a name or an IP address.";

    private static string? UserProblemOf(ProxyDetails proxy)
    {
        if (proxy.User is null && proxy.Password is not null) return "A password needs a user.";

        // Everything after the first colon would count as the password
        return proxy.User?.Contains(':') is true && proxy.Scheme is not ProxyScheme.Socks5
            ? "The user of an HTTP proxy can't contain a colon."
            : CredentialProblemOf(proxy.User, "user");
    }

    private static string? CredentialProblemOf(string? text, string field)
    {
        if (text is null) return null;
        if (text.Any(char.IsControl)) return $"The {field} can't contain control characters.";

        return Encoding.UTF8.GetByteCount(text) > MaxCredentialBytes
            ? $"The {field} can have up to {MaxCredentialBytes} bytes."
            : null;
    }

    private static string? LengthProblemOf(string? text, string field, int limit) =>
        text?.Length > limit
            ? $"The {field} can have up to {limit} characters."
            : null;

    private static string? CountryProblemOf(string? country) =>
        country is null || (country.Length == 2 && country.All(char.IsAsciiLetterUpper))
            ? null
            : "The country is a code of two letters, such as AT.";
}
