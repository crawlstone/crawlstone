using Bogus;
using Crawlstone.Components.Ui.DataDisplay;

namespace Crawlstone.Tests.Components.Ui.DataDisplay.Support;

public class DataDisplayTestData(Faker faker)
{
    private static readonly string[] Hosts =
    [
        "gruber-bau.example",
        "huber-elektro.example",
        "wagner.example",
        "pichler.example",
        "steiner.example",
        "moser.example",
        "hofer.example",
        "leitner.example"
    ];

    private static readonly string[] TableLabels =
    [
        "Jobs",
        "Finished jobs",
        "Requests"
    ];

    private static readonly string[] HostTitles =
    [
        "Host",
        "Site"
    ];

    private static readonly string[] PagesTitles =
    [
        "Pages",
        "Results"
    ];

    private static readonly string[] EmptyTexts =
    [
        "No jobs started yet.",
        "No requests yet.",
        "No API keys yet."
    ];

    private static readonly string[] ActionLabels =
    [
        "Start a crawl",
        "Create a key",
        "Open the playground"
    ];

    // A Monday morning in 2026 plus up to a month, so every test runs at its own fixed instant
    public DateTimeOffset Now { get; } =
        new DateTimeOffset(2026, 3, 2, 8, 0, 0, TimeSpan.Zero).AddMinutes(faker.Random.Int(0, 60 * 24 * 30));

    // Two hours ahead of UTC, so a test sees that the exact time is the local one
    public TimeZoneInfo LocalZone { get; } =
        TimeZoneInfo.CreateCustomTimeZone("test-plus-two", TimeSpan.FromHours(2), "Test +02:00", "Test +02:00");

    public string TableLabel { get; } = faker.PickRandom(TableLabels);

    public string HostTitle { get; } = faker.PickRandom(HostTitles);

    public string PagesTitle { get; } = faker.PickRandom(PagesTitles);

    public IReadOnlyList<JobRow> Jobs { get; } =
    [
        .. faker
            .PickRandom(Hosts, 3)
            .Select((host, index) => new JobRow(host, index + 1, faker.Random.Int(1_000, 99_999)))
    ];

    // The same jobs in the other order, as a second source would list them
    public IReadOnlyList<JobRow> ReversedJobs => [.. Jobs.Reverse()];

    public string EmptyText { get; } = faker.PickRandom(EmptyTexts);

    public int PageSize { get; } = faker.Random.Int(3, 8);

    public string ActionLabel { get; } = faker.PickRandom(ActionLabels);

    // Rows enough to need virtualization, numbered from one and named after the curated hosts
    public IReadOnlyList<JobRow> ManyJobs(int count) =>
    [
        .. Enumerable
            .Range(1, count)
            .Select(number => new JobRow(Hosts[number % Hosts.Length], number % 4 + 1, number))
    ];

    private static readonly string[] Languages = ["C#", "HTML", "JSON", "letter.html"];

    // How long a code block says "Copied", as the brief fixes it
    public TimeSpan CopiedFor { get; } = TimeSpan.FromSeconds(2);

    // How often a relative time rereads the clock
    public TimeSpan RefreshEvery { get; } = TimeSpan.FromMinutes(1);

    public string Language { get; } = faker.PickRandom(Languages);

    // What a browser without the clipboard API reports
    public string ScriptError { get; } = "Cannot read properties of undefined (reading 'writeText')";

    public IReadOnlyList<string> CodeLinesInOrder { get; } = [.. faker.PickRandom(CodeLines, 3)];

    private static readonly string[] CodeLines =
    [
        "curl https://crawlstone.example.com/api/v1/scrape \\",
        "  -H \"Authorization: Bearer $CRAWLSTONE_KEY\" \\",
        "  -d '{\"url\": \"https://example.com\"}'",
        "var page = await client.ScrapeAsync(url);",
        "Console.WriteLine(page.Markdown);"
    ];

    public string Code => string.Join("\n", CodeLinesInOrder);

}
