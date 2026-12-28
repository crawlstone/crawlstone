using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Proxies.Options;

/// <summary>
/// <see cref="ProxiesOptions"/> as the dashboard edits them.
/// </summary>
public static class ProxiesSection
{
    public static EditableSection Editable { get; } = new(
        ProxiesOptions.Section,
        "Proxies",
        [
            new(
                Name: nameof(ProxiesOptions.Use),
                Label: "Use proxies",
                Help: "With Always a page fails when no proxy works.")
            {
                Choices =
                [
                    new(nameof(ProxyPolicy.Blocked), "Where a site refuses Crawlstone"),
                    new(nameof(ProxyPolicy.Always), "Always"),
                    new(nameof(ProxyPolicy.Never), "Never")
                ]
            },
            new(
                Name: nameof(ProxiesOptions.StickyMinutes),
                Label: "Stay with a proxy",
                Help: "How long a site keeps the proxy it was last fetched through.")
            {
                Unit = "minutes"
            },
            new(
                Name: nameof(ProxiesOptions.FailuresToRest),
                Label: "Failures before a rest",
                Help: "After how many failures in a row a proxy rests."),
            new(
                Name: nameof(ProxiesOptions.RestMinutes),
                Label: "First rest",
                Help: "How long a proxy rests at first. Each further rest is twice as long, up to two hours.")
            {
                Unit = "minutes"
            },
            new(
                Name: nameof(ProxiesOptions.TestUrl),
                Label: "Test page",
                Help: "What a proxy has to reach to pass its test. The page sees your proxies' addresses. Empty "
                    + "for no tests.")
        ])
    {
        Description = "When pages go through a proxy, and when a proxy that fails takes a rest."
    };
}
