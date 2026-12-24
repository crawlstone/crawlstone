using System.ComponentModel.DataAnnotations;
using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Proxies;

[RuntimeSettings("Proxies", Order = 15)]
public sealed class ProxiesOptions : IValidatableObject
{
    [Setting(
        "Use proxies",
        "Blocked: where a site refuses Crawlstone or can't be reached. Always: for every page, and a page "
        + "fails when no proxy works. Never: not at all.")]
    public ProxyPolicy Use { get; set; } = ProxyPolicy.Blocked;

    [Setting("Stay with a proxy", "How long a site keeps the proxy it was last fetched through.", Unit = "minutes")]
    [Range(0, 1_440)]
    public int StickyMinutes { get; set; } = 30;

    [Setting("Failures before a rest", "After how many failures in a row a proxy rests."), Range(1, 100)]
    public int FailuresToRest { get; set; } = 3;

    [Setting("First rest", "How long a proxy rests at first; each further rest is twice as long, up to two hours.",
        Unit = "minutes")]
    [Range(1, 120)]
    public int RestMinutes { get; set; } = 10;

    [Setting("Test page", "What a proxy has to reach to pass its test. Empty for no tests.")]
    public string TestUrl { get; set; } = "https://api.ipify.org/";

    [Setting(
        "Allowed private proxies",
        "Hosts, or host:port, of proxies that may have a private address. Every other proxy at one stays unused.")]
    public string[] AllowedPrivateHosts { get; set; } = [];

    public Uri? FindTestPage() => TestUrl.Length == 0 ? null : new Uri(TestUrl);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (TestUrl.Length > 0 && !IsWebAddress(TestUrl))
            yield return new ValidationResult("Enter an http or https URL without a password.", [nameof(TestUrl)]);

        if (AllowedPrivateHosts.Any(entry => !Uri.TryCreate($"http://{entry.Trim()}", UriKind.Absolute, out _)))
            yield return new ValidationResult("Enter hosts, or host:port.", [nameof(AllowedPrivateHosts)]);
    }

    private static bool IsWebAddress(string text) =>
        Uri.TryCreate(text, UriKind.Absolute, out var url)
        && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps)
        && url.UserInfo.Length == 0;
}
