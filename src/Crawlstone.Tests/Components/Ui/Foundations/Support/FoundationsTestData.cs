using Bogus;

namespace Crawlstone.Tests.Components.Ui.Foundations.Support;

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

    // Names with the initials an avatar shows for them, its first and last word's first letters
    private static readonly PersonName[] People =
    [
        new("Anna Gruber", "AG"),
        new("Lukas Huber", "LH"),
        new("Sophie Wagner", "SW"),
        new("Florian Pichler", "FP"),
        new("Katharina Maria Steiner", "KS")
    ];

    private static readonly string[] ProgressTexts = ["48 of 120 letters", "3 of 7 profiles", "1 200 of 4 000 rows"];

    private static readonly string[] Modifiers = ["Ctrl", "Shift", "Alt"];

    public PersonName Person { get; } = faker.PickRandom(People);

    // A suffix per test, so a picture that failed in one test is never the one another test expects
    public TestValue<string> ImageUrl { get; } =
        new TestValue<string>($"images/{faker.Random.AlphaNumeric(6)}.png")
            .SetUpdated($"images/{faker.Random.AlphaNumeric(6)}-new.png");

    public string ProgressText { get; } = faker.PickRandom(ProgressTexts);

    public string Modifier { get; } = faker.PickRandom(Modifiers);
}
