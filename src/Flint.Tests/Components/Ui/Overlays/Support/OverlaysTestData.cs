using Bogus;
using Flint.Components.Ui.Foundations;

namespace Flint.Tests.Components.Ui.Overlays.Support;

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

    private static readonly string[] TriggerLabels =
    [
        "Job actions",
        "Queue status",
        "More actions"
    ];

    private static readonly string[] Paragraphs =
    [
        "A crawl fetches one page per host at a time.",
        "A blocked request is retried in the browser.",
        "The oldest pages leave the cache first."
    ];

    private static readonly string[] ToastTitles =
        ["Crawl paused", "Settings saved", "Job started", "API key rotated"];

    private static readonly string[] ToastDescriptions =
    [
        "No page is fetched until you resume it.",
        "Its cached pages went with it.",
        "The proxy did not answer. Try again in a minute."
    ];

    private static readonly string[] ToastActions = ["Undo", "Retry", "View"];

    public DialogText Dialog { get; } = faker.PickRandom(Dialogs);

    public string Hint { get; } = faker.PickRandom(Hints);

    public string TriggerLabel { get; } = faker.PickRandom(TriggerLabels);

    public string Paragraph { get; } = faker.PickRandom(Paragraphs);

    // A class a page adds to place a component, never one of the component's own
    public string CssClass { get; } = $"page-{faker.Random.AlphaNumeric(6)}";

    // An allowed title, and one a character longer than a toast takes
    public TestValue<string> ToastTitle { get; } =
        new TestValue<string>(faker.PickRandom(ToastTitles))
            .SetInvalid(TitleOf(81));

    public string LongestToastTitle { get; } = TitleOf(80);

    public string ToastDescription { get; } = faker.PickRandom(ToastDescriptions);

    public string ToastActionText { get; } = faker.PickRandom(ToastActions);

    // A Monday morning in 2026 plus up to a month, so every test runs at its own fixed instant
    public DateTimeOffset Now { get; } =
        new DateTimeOffset(2026, 3, 2, 8, 0, 0, TimeSpan.Zero).AddMinutes(faker.Random.Int(0, 60 * 24 * 30));

    // How long a toast stays without a pointer or focus on it
    public TimeSpan ToastLifetime { get; } = TimeSpan.FromSeconds(5);

    // A title of the given length, words of a real notification cut to fit
    private static string TitleOf(int length) =>
        string.Concat(Enumerable.Repeat("The crawl of gruber-bau.example stopped at its limit. ", 2))[..length];
}
