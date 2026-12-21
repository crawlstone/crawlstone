using Bogus;
using Flint.Components.Ui.Foundations;
using Flint.Components.Ui.Primitives;

namespace Flint.Tests.Components.Ui.Navigation.Support;

public class NavigationTestData(Faker faker)
{
    private static readonly NavigationLink[] Links =
    [
        new("jobs", "Jobs", IconName.Inbox, "inbox"),
        new("crawls", "Crawls", IconName.Send, "send"),
        new("documents", "Documents", IconName.FileText, "file-text"),
        new("members", "Members", IconName.Users, "users"),
        new("reports", "Reports", IconName.Mail, "mail"),
        new("settings", "Settings", IconName.Settings, "settings")
    ];

    private static readonly string[] SidebarLabels = ["Main", "Workspace"];

    private static readonly string[] GroupHeadings =
    [
        "Scraping",
        "Your work",
        "Administration"
    ];

    private static readonly string[] StatusLabels = ["Unread", "Live", "Needs review"];

    private static readonly string[] Workspaces =
    [
        "weboost",
        "Staging",
        "Research"
    ];

    // A class and a test id per test, for the attributes a part passes on to its element
    public string ExtraClass { get; } = $"extra-{faker.Random.AlphaNumeric(6)}";

    public string TestId { get; } = $"part-{faker.Random.AlphaNumeric(6)}";

    // Three links of a group in a drawn order; Many holds every link, for a sidebar that outgrows its height
    public IReadOnlyList<NavigationLink> GroupLinks { get; } = [.. faker.PickRandom(Links, 3)];

    public IReadOnlyList<NavigationLink> ManyLinks { get; } = [.. faker.Random.Shuffle(Links)];

    public string SidebarLabel { get; } = faker.PickRandom(SidebarLabels);

    public string GroupHeading { get; } = faker.PickRandom(GroupHeadings);

    public int Count { get; } = faker.Random.Int(1, 999);

    // A count with a thousands group, which the culture separates its own way
    public int LargeCount { get; } = faker.Random.Int(1_000, 99_999);

    public Tone StatusTone { get; } = faker.PickRandom(Tone.Signal, Tone.Success, Tone.Warning);

    public string StatusLabel { get; } = faker.PickRandom(StatusLabels);

    public string Workspace { get; } = faker.PickRandom(Workspaces);

    // The first link's text with the count after it, as a screen reader reads the item
    public string LabelWithCount => $"{GroupLinks[0].Label} {Count}";
}
