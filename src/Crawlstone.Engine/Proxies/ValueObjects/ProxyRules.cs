using System.Globalization;
using System.Net;
using System.Text;
using Crawlstone.Engine.Infrastructure.Errors;
using FluentValidation;

namespace Crawlstone.Engine.Proxies.ValueObjects;

/// <summary>
/// Normalizes the fields of a proxy and holds their rules; a message never repeats what was entered.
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

    public static IRuleBuilderOptions<T, string> ProxyHost<T>(this IRuleBuilder<T, string> rule) =>
        rule
            .Must(IsHost)
            .WithMessage("The host must be a name or an IP address.");

    public static IRuleBuilderOptions<T, int> ProxyPort<T>(this IRuleBuilder<T, int> rule) =>
        rule
            .InclusiveBetween(1, 65_535)
            .WithMessage("The port must be between 1 and 65535.");

    /// <summary>
    /// What a user or a password may be; <paramref name="field"/> names it in the message.
    /// </summary>
    public static IRuleBuilderOptions<T, string?> ProxyCredential<T>(
        this IRuleBuilder<T, string?> rule, string field) =>
        rule
            .Must(text => text?.Any(char.IsControl) is not true)
            .WithMessage($"The {field} can't contain control characters.")
            .Must(text => text is null || Encoding.UTF8.GetByteCount(text) <= MaxCredentialBytes)
            .WithMessage($"The {field} can have up to {MaxCredentialBytes} bytes.");

    public static IRuleBuilderOptions<T, string?> ProxyName<T>(this IRuleBuilder<T, string?> rule) =>
        rule
            .MaximumLength(MaxLabelLength)
            .WithMessage("The name can have up to {MaxLength} characters.");

    public static IRuleBuilderOptions<T, string?> ProxyNote<T>(this IRuleBuilder<T, string?> rule) =>
        rule
            .MaximumLength(MaxNoteLength)
            .WithMessage("The note can have up to {MaxLength} characters.");

    public static IRuleBuilderOptions<T, string?> CountryCode<T>(this IRuleBuilder<T, string?> rule) =>
        rule
            .Must(country => country is null || (country.Length == 2 && country.All(char.IsAsciiLetterUpper)))
            .WithMessage("The country is a code of two letters, such as AT.");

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

        // One address has many spellings, and each would count as a proxy of its own
        if (name.Contains(':') && IPAddress.TryParse(name, out var address)) return address.ToString();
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

    private static bool IsHost(string host) =>
        Uri.CheckHostName(host) is UriHostNameType.Dns or UriHostNameType.IPv4 or UriHostNameType.IPv6
            && host.All(char.IsAscii);
}
