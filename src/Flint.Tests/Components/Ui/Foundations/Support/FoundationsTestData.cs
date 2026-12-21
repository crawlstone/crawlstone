using Bogus;

namespace Flint.Tests.Components.Ui.Foundations.Support;

public class FoundationsTestData(Faker faker)
{
    private static readonly string[] ActionLabels =
    [
        "Rotate key",
        "Start crawl",
        "Retry failed",
        "Pause job",
        "Restore version"
    ];

    private static readonly string[] ProgressLabels =
    [
        "Pages scraped",
        "Results fetched",
        "Sitemaps read"
    ];

    private static readonly string[] LinkPaths =
    [
        "audit-log",
        "settings/proxies",
        "jobs",
        "request-log/today"
    ];

    private static readonly string[] StateNames =
    [
        "Running",
        "Paused",
        "Failed",
        "Queued",
        "Draft",
        "Unread"
    ];

    private static readonly string[] Keys = ["Esc", "Enter", "K", "Tab", "G"];

    public string ActionLabel { get; } = faker.PickRandom(ActionLabels);

    public string ProgressLabel { get; } = faker.PickRandom(ProgressLabels);

    public string LinkPath { get; } = faker.PickRandom(LinkPaths);

    // A class a page adds to place a component, never one of the component's own
    public string CssClass { get; } = $"page-{faker.Random.AlphaNumeric(6)}";

    public string StateName { get; } = faker.PickRandom(StateNames);

    public string Key { get; } = faker.PickRandom(Keys);
}
