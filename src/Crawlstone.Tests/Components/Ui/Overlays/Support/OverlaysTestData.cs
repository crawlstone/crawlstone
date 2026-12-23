using Bogus;
using Crawlstone.Components.Ui.Foundations;

namespace Crawlstone.Tests.Components.Ui.Overlays.Support;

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

    // Each starts with a letter of its own, so a typed letter matches exactly one of them
    private static readonly string[] Actions =
        ["Rename", "Duplicate", "Archive", "Move to folder", "Export PDF", "Share link", "Pause sending", "Lock"];

    // Two actions sharing a first letter that no action above starts with, so typing it cycles between them
    private static readonly string[][] SameLetterActions =
    [
        ["Copy link", "Close campaign"],
        ["Tag profile", "Translate letter"],
        ["Book a call", "Bundle letters"]
    ];

    private static readonly ShortcutKeys[] Shortcuts =
    [
        new("Ctrl+D", ["Ctrl", "D"]),
        new("Shift+Ctrl+P", ["Shift", "Ctrl", "P"]),
        new("F2", ["F2"])
    ];

    private static readonly string[] Labels = ["Spring mailing", "Gruber Bau GmbH", "Queue"];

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

    // Cities no name above contains
    private static readonly string[] ForeignCities = ["Paris", "Porto", "Turin", "Zagreb"];

    private static readonly string[] FieldLabels = ["Recipient city", "Sender city", "Branch city"];

    private static readonly string[] Placeholders = ["Type a city", "Graz or Linz"];

    private static readonly PaletteCommand[] Commands =
    [
        new("Open inbox", "inbox"),
        new("Create campaign", "campaign"),
        new("Send test letter", "test"),
        new("Rotate API key", "key"),
        new("Export report", "report"),
        new("Switch theme", "theme")
    ];

    private static readonly string[] GroupHeadings = ["Go to", "Letters", "Settings"];

    private static readonly string[] PaletteTitles = ["Command palette", "Search commands"];

    // Sets of choices a menu offers as radio items, each starting with a letter of its own
    private static readonly string[][] ChoiceSets =
    [
        ["Light", "Dark", "System"],
        ["Daily", "Weekly", "Monthly"],
        ["Newest first", "Oldest first", "By name"]
    ];

    public IReadOnlyList<string> MenuActions { get; } = [.. faker.PickRandom(Actions, 4)];

    // A hundred menu items or commands of distinct texts, numbered so their order reads at a glance
    public IReadOnlyList<string> ManyEntryTexts { get; } =
        [.. Enumerable.Range(1, 100).Select(number => $"{faker.PickRandom(Actions)} {number:000}")];

    public IReadOnlyList<string> SameLetter { get; } = faker.PickRandom(SameLetterActions);

    public ShortcutKeys Shortcut { get; } = faker.PickRandom(Shortcuts);

    public string MenuLabel { get; } = faker.PickRandom(Labels);

    public IReadOnlyList<string> MenuChoices { get; } = faker.PickRandom(ChoiceSets);

    // The second line of a label, such as the email under an account's name
    public string MenuLabelDetail { get; } = faker.Internet.Email();

    // Icons whose enum name is their Lucide name, so their data-icon is the kebab-case name
    public IconName ItemIcon { get; } = faker.PickRandom(IconName.Pencil, IconName.Copy, IconName.Trash, IconName.Send);

    public IReadOnlyList<City> Cities { get; } = CityList;

    // A chosen city and, for a change, another one
    public TestValue<City> City { get; } =
        new TestValue<City>(faker.PickRandom(CityList[..5]))
            .SetUpdated(faker.PickRandom(CityList[5..]));

    public string ForeignCity { get; } = faker.PickRandom(ForeignCities);

    public string FieldLabel { get; } = faker.PickRandom(FieldLabels);

    // The control id a FormField hands its control, unlike any id the components make themselves
    public string FieldId { get; } = $"city-field-{faker.Random.AlphaNumeric(6)}";

    public string Placeholder { get; } = faker.PickRandom(Placeholders);

    // Four commands in a drawn order, each found alone by its word
    public IReadOnlyList<PaletteCommand> PaletteCommands { get; } = [.. faker.PickRandom(Commands, 4)];

    public string GroupHeading { get; } = faker.PickRandom(GroupHeadings);

    // Three distinct headings in a drawn order
    public IReadOnlyList<string> Headings { get; } = [.. faker.Random.Shuffle(GroupHeadings)];

    public string PaletteTitle { get; } = faker.PickRandom(PaletteTitles);
}
