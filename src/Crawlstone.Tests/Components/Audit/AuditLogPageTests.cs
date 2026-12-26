using Crawlstone.Components.Audit;
using Crawlstone.Engine.Audit;
using Crawlstone.Engine.Audit.Entries;
using Crawlstone.Tests.Components.Audit.Support;
using Crawlstone.Tests.Testing.Components;
using Crawlstone.Tests.Testing.Extensions;
using Crawlstone.Ui.Forms.Selects;
using Crawlstone.Ui.Overlays.Toasts;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Tests.Components.Audit;

public class AuditLogPageTests : ComponentTestBase
{
    private static readonly DateTimeOffset Now = new(2026, 11, 2, 12, 0, 0, TimeSpan.Zero);

    private readonly StubAuditReader _log = new();

    public AuditLogPageTests()
    {
        Services.AddSingleton<IAuditReader>(_log);
        Services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));
        Services.AddSingleton<ToastService>();
    }

    [Fact]
    public void Given_Entries_Of_Two_Days_Each_Day_Holds_Its_Sentences()
    {
        // Arrange
        _log.Entries.AddRange(
        [
            Entry(1, Now.AddMinutes(-5), "Anna", "rotated the key Outreach"),
            Entry(2, Now.AddDays(-1), null, "finished a crawl")
        ]);

        // Act
        var cut = Render<AuditLogPage>();

        // Assert
        cut.WaitForAssertion(() => cut.FindAll(".audit-day").Should().HaveCount(2));
        cut.FindAll("h2").Select(heading => heading.TextContent).Should().Equal("Today", "Yesterday");
        cut.FindAll(".audit-sentence")[0].TextContent.Trim().Should().Be("Anna rotated the key Outreach");
        cut.FindAll(".audit-sentence")[1].TextContent.Trim().Should().Be("Crawlstone finished a crawl");
    }

    [Theory]
    [InlineData("Scheme", "Http", "HTTP")]
    [InlineData("Scheme", "Https", "HTTPS")]
    [InlineData("Scheme", "Socks5", "SOCKS5")]
    [InlineData("Note", "Http", "Http")]
    public void Given_A_New_Proxy_Its_Scheme_Reads_As_On_The_Proxies_Page(string label, string stored, string shown)
    {
        // Arrange
        _log.Entries.Add(Entry(1, Now, "Anna", "added the proxy Vienna") with
        {
            Area = "Proxies",
            Changes = [new AuditChange(label, null, stored)]
        });

        // Act
        var cut = Render<AuditLogPage>();

        // Assert
        cut.WaitForAssertion(() => cut.Find("dd").TextContent.Trim().Should().Be(shown));
    }

    [Fact]
    public void Given_Changes_They_Show_Old_And_New_And_A_Secret_Only_That_It_Changed()
    {
        // Arrange
        var entry = Entry(1, Now, "Anna", "changed Fetching") with
        {
            Changes = [new AuditChange("Respect", "true", "false"), new AuditChange("Key", null, null, true)]
        };
        _log.Entries.Add(entry);

        // Act
        var cut = Render<AuditLogPage>();

        // Assert
        cut.WaitForAssertion(() => cut.FindAll("dd").Should().HaveCount(2));
        cut.FindAll("dd")[0].TextContent.Should().ContainAll("Before", "On", "After", "Off");
        cut.FindAll("dd")[1].TextContent.Trim().Should().Be("Changed. Secret values are never kept.");
    }

    [Fact]
    public void Given_No_Entry_It_Says_So_And_Offers_The_Settings()
    {
        // Act
        var cut = Render<AuditLogPage>();

        // Assert
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Nothing was changed yet."));
        cut.Find(".empty-state a").GetAttribute("href").Should().Be("/settings");
    }

    [Fact]
    public void Given_Filters_In_The_Address_The_Log_Is_Asked_For_Them()
    {
        // Arrange
        Services.GetRequiredService<NavigationManager>().NavigateTo("/audit-log?actor=Anna&area=Settings&range=24h");
        var filter = new AuditFilter
        {
            Actor = "Anna",
            Area = "Settings",
            From = Now.AddDays(-1)
        };

        // Act
        var cut = Render<AuditLogPage>();

        // Assert
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("No changes match these filters."));
        _log.Asked[^1].Should().Be(filter);
    }

    [Fact]
    public void Given_A_Full_Page_Show_Older_Appends_The_Next()
    {
        // Arrange
        _log.Entries.AddRange(Enumerable.Range(1, 51).Select(number => Entry(number, Now, "Anna", $"change {number}")));
        var cut = Render<AuditLogPage>();
        cut.WaitForAssertion(() => cut.FindAll(".audit-entry").Should().HaveCount(50));

        // Act
        cut.Find(".audit-older").Click();

        // Assert
        cut.WaitForAssertion(() => cut.FindAll(".audit-entry").Should().HaveCount(51));
        cut.FindAll(".audit-older").Should().BeEmpty();
    }

    [Fact]
    public void Given_The_Last_Older_Entries_The_First_That_Came_Is_Focused()
    {
        // Arrange
        _log.Entries.AddRange(Enumerable.Range(1, 52).Select(number => Entry(number, Now, "Anna", $"change {number}")));
        var cut = Render<AuditLogPage>();
        cut.WaitForAssertion(() => cut.FindAll(".audit-entry").Should().HaveCount(50));

        // Act
        cut.Find(".audit-older").Click();

        // Assert
        cut.WaitForAssertion(() => JSInterop.FocusCalls.Should().ContainSingle());
        var entry = cut.FindAll(".audit-entry")[50];
        JSInterop.FocusedReferenceId.Should().Be(entry.ReferenceId);
        entry.GetAttribute("tabindex").Should().Be("-1");
    }

    [Fact]
    public void Given_An_Unknown_Area_In_The_Address_It_Counts_As_No_Filter()
    {
        // Arrange
        Services.GetRequiredService<NavigationManager>().NavigateTo("/audit-log?area=Nonsense");

        // Act
        var cut = Render<AuditLogPage>();

        // Assert
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Nothing was changed yet."));
        cut.FindAll("button").Should().NotContain(button => button.TextContent.Trim() == "Clear filters");
        _log.Asked[^1].Should().Be(new AuditFilter());
    }

    [Fact]
    public void Given_An_Unreadable_Log_It_Says_So_And_Tries_Again()
    {
        // Arrange
        _log.Failure = new TimeoutException();
        var cut = Render<AuditLogPage>();
        var content = cut.Find(".audit").ReferenceId;
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("The audit log couldn't be read."));
        _log.Failure = null;

        // Act
        cut.Find(".empty-state button").Click();

        // Assert
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Nothing was changed yet."));
        JSInterop.FocusedReferenceId.Should().Be(content);
    }

    [Fact]
    public async Task Given_Filters_Just_Cleared_The_Next_One_Does_Not_Bring_Them_Back()
    {
        // Arrange
        var browser = new SlowNavigation("/audit-log?actor=Anna");
        Services.AddSingleton<NavigationManager>(browser);
        var cut = Render<AuditLogPage>();
        var next = cut
            .FindComponents<Select<string>>()
            .Select(select => select.Instance)
            .Single(select => select.Label == "Time range");
        await cut.FindAll("button").First(button => button.TextContent.Trim() == "Clear filters").ClickAsync();

        // Act
        await cut.InvokeAsync(() => next.ValueChanged.InvokeAsync("7d"));
        await cut.InvokeAsync(browser.DeliverAll);

        // Assert
        browser.Shown.Should().Be("/audit-log?range=7d");
    }

    [Fact]
    public void Given_Names_That_Cannot_Be_Read_The_Entries_Show_Without_An_Error()
    {
        // Arrange
        _log.Entries.Add(Entry(1, Now, "Anna", "rotated the key Outreach"));
        _log.ActorsAnswer = Task.FromException<IReadOnlyList<string>>(new TimeoutException());

        // Act
        var cut = Render<AuditLogPage>();

        // Assert
        cut.WaitForAssertion(() => cut.FindAll(".audit-entry").Should().ContainSingle());
        cut.FindAll("[role=alert]").Should().BeEmpty();
    }

    [Fact]
    public void Given_Names_Still_On_Their_Way_The_Entries_Show_Already()
    {
        // Arrange
        _log.Entries.Add(Entry(1, Now, "Anna", "rotated the key Outreach"));
        _log.ActorsAnswer = new TaskCompletionSource<IReadOnlyList<string>>().Task;

        // Act
        var cut = Render<AuditLogPage>();

        // Assert
        cut.WaitForAssertion(() => cut.FindAll(".audit-entry").Should().ContainSingle());
    }

    [Fact]
    public void Given_Something_New_Its_Values_Show_Alone()
    {
        // Arrange
        var entry = Entry(1, Now, "Anna", "issued the key Outreach") with
        {
            Changes = [new AuditChange("Limit", null, "Default"), new AuditChange("Expires", null, "Never")]
        };
        _log.Entries.Add(entry);

        // Act
        var cut = Render<AuditLogPage>();

        // Assert
        cut.WaitForAssertion(() => cut.FindAll("dd").Should().HaveCount(2));
        cut.FindAll("dd").Select(value => value.TextContent.Trim()).Should().Equal("Default", "Never");
    }

    [Fact]
    public void Given_An_Old_Entry_With_The_Providers_Enum_Name_It_Reads_As_The_Provider_Is_Written()
    {
        // Arrange
        var entry = Entry(1, Now, "Anna", "changed Search") with
        {
            Changes = [new AuditChange("Provider order", "SearXng\nBrave", "Brave")]
        };
        _log.Entries.Add(entry);

        // Act
        var cut = Render<AuditLogPage>();

        // Assert
        cut.WaitForAssertion(() => cut.FindAll("dd").Should().HaveCount(1));
        cut.Find(".audit-value").TextContent.Should().Contain("SearXNG\nBrave");
    }

    [Fact]
    public void Given_Entries_On_Their_Way_A_Skeleton_Shows()
    {
        // Arrange
        _log.Holds = true;

        // Act
        var cut = Render<AuditLogPage>();

        // Assert
        cut.Find("[aria-busy=true]");
    }

    private static AuditEntry Entry(int number, DateTimeOffset at, string? actor, string action) =>
        new(
            Id: new Guid(number, 0, 0, new byte[8]),
            At: at,
            Actor: actor,
            Area: "Settings",
            Action: action,
            Changes: []);
}
