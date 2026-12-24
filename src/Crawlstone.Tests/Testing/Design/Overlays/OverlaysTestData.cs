using Bogus;
using Crawlstone.Ui.Foundations.Icons;

namespace Crawlstone.Tests.Testing.Design.Overlays;

public class OverlaysTestData(Faker faker)
{
    // A dialog's title with the sentence that describes it, as a confirm names its effect
    private static readonly DialogText[] Dialogs =
    [
        new("Edit proxy", "Requests to its hosts go through this proxy."),
        new("Delete the job?", "Its scraped pages are deleted with it."),
        new("Rotate the API key?", "The old key stops working at once."),
        new("Pause the crawl?", "No page is fetched until it resumes.")
    ];

    private static readonly string[] Hints =
    [
        "Copies the link to this job",
        "Downloads the markdown",
        "Opens the audit log",
        "Shows the last run"
    ];

    private static readonly string[] Paragraphs =
    [
        "A crawl fetches one page per host at a time.",
        "A blocked request is retried in the browser.",
        "The oldest pages leave the cache first."
    ];

    public DialogText Dialog { get; } = faker.PickRandom(Dialogs);

    public string Hint { get; } = faker.PickRandom(Hints);

    public string Paragraph { get; } = faker.PickRandom(Paragraphs);

    // A Monday morning in 2026 plus up to a month, so every test runs at its own fixed instant
    public DateTimeOffset Now { get; } =
        new DateTimeOffset(2026, 3, 2, 8, 0, 0, TimeSpan.Zero).AddMinutes(faker.Random.Int(0, 60 * 24 * 30));

    private static readonly ShortcutKeys[] Shortcuts =
    [
        new("Ctrl+D", ["Ctrl", "D"]),
        new("Shift+Ctrl+P", ["Shift", "Ctrl", "P"]),
        new("F2", ["F2"])
    ];

    // No name holds another's first three letters, so typing them finds exactly that city
    private static readonly City[] CityList =
    [
        new("Graz", "Steiermark"),
        new("Linz", "Oberösterreich"),
        new("Salzburg", "Salzburg"),
        new("Innsbruck", "Tirol"),
        new("Klagenfurt", "Kärnten"),
        new("Villach", "Kärnten"),
        new("Dornbirn", "Vorarlberg"),
        new("Feldkirch", "Vorarlberg"),
        new("Steyr", "Oberösterreich"),
        new("Wels", "Oberösterreich")
    ];

    private static readonly string[] Placeholders = ["Type a city", "Graz or Linz"];

    public ShortcutKeys Shortcut { get; } = faker.PickRandom(Shortcuts);

    // A chosen city and, for a change, another one
    public TestValue<City> City { get; } =
        new TestValue<City>(faker.PickRandom(CityList[..5]))
            .SetUpdated(faker.PickRandom(CityList[5..]));

    public string Placeholder { get; } = faker.PickRandom(Placeholders);
}
