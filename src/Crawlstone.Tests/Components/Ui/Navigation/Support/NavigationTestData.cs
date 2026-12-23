using Bogus;
using Crawlstone.Components.Ui.Foundations;
using Crawlstone.Components.Ui.Primitives;

namespace Crawlstone.Tests.Components.Ui.Navigation.Support;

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
        "Crawlstone",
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

    private static readonly string[] TabTitles =
        ["Letters", "Recipients", "Schedule", "Replies", "History", "Settings"];

    // Icons a tab may carry, with the slug the rendered icon names
    private static readonly Dictionary<IconName, string> TabIcons = new()
    {
        [IconName.Mail] = "mail",
        [IconName.Users] = "users",
        [IconName.Calendar] = "calendar"
    };

    private static readonly string[] TabsLabels = ["Campaign details", "Template settings", "Profile details"];

    // A trail runs from a section through one of its subjects to a page of that subject
    private static readonly string[] Sections = ["Campaigns", "Templates", "Profiles"];

    private static readonly string[] Subjects = ["Spring mailing", "Vienna dentists", "Trade fair follow-up"];

    private static readonly string[] SubjectPages = ["Letters", "Recipients", "Schedule"];

    private static readonly string[] LongSubjects =
    [
        "Follow-up letters to every dental practice in Lower Austria after the spring trade fair",
        "Second reminder for architects in Vienna and Graz who asked for the brochure last year"
    ];

    private static readonly string[] TrailLabels = ["Campaign trail", "Template trail"];

    private static readonly string[] PersonNames = ["Anna Gruber", "Lukas Huber", "Sophie Wagner"];

    // Three tabs in a drawn order; Many holds every title, for a list that outgrows its box
    public IReadOnlyList<NavigationTab> Tabs { get; } = [.. faker.PickRandom(TabTitles, 3).Select(TabOf)];

    public IReadOnlyList<NavigationTab> ManyTabs { get; } = [.. faker.Random.Shuffle(TabTitles).Select(TabOf)];

    public string TabsLabel { get; } = faker.PickRandom(TabsLabels);

    public IconName TabIcon { get; } = faker.PickRandom(TabIcons.Keys.ToArray());

    public string TabIconSlug => TabIcons[TabIcon];

    public IReadOnlyList<NavigationCrumb> Trail { get; } =
        TrailOf(faker.PickRandom(Sections), faker.PickRandom(Subjects), faker.PickRandom(SubjectPages));

    public IReadOnlyList<NavigationCrumb> LongTrail { get; } =
        TrailOf(faker.PickRandom(Sections), faker.PickRandom(LongSubjects), faker.PickRandom(SubjectPages));

    public string TrailLabel { get; } = faker.PickRandom(TrailLabels);

    public string PersonName { get; } = faker.PickRandom(PersonNames);

    private static NavigationTab TabOf(string title) => new(title.ToLowerInvariant(), title, $"The {title} panel.");

    // Each page's address extends its parent's: campaigns, campaigns/spring-mailing, campaigns/spring-mailing/letters
    private static IReadOnlyList<NavigationCrumb> TrailOf(params string[] pages) =>
        [.. pages.Select((page, depth) => new NavigationCrumb(AddressOf(pages[..(depth + 1)]), page))];

    private static string AddressOf(string[] pages) =>
        string.Join('/', pages.Select(page => page.ToLowerInvariant().Replace(' ', '-')));
}
