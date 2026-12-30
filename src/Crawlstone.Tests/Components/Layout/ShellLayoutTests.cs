using Crawlstone.Common.Browser;
using Crawlstone.Common.Navigation;
using Crawlstone.Dashboard.Common.Themes;
using Crawlstone.Components.Layout;
using Crawlstone.Tests.Components.Layout.Support;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Components.Layout;

public class ShellLayoutTests : ShellTestBase
{
    [Fact]
    public void Shows_The_Page_Beside_A_Link_To_Every_Page_Of_The_Dashboard()
    {
        // Act
        var cut = RenderShellAt(NavEntries.Home);

        // Assert
        cut.Find("main").TextContent.Should().Contain(Data.Overlays.Paragraph);
        cut.FindAll(".shell-sidebar a.sidebar-item-link")
            .Select(link => link.GetAttribute("href"))
            .Should()
            .Equal(NavEntries.All.Select(entry => entry.Href));
    }

    [Fact]
    public async Task Keeps_Focus_In_The_Content_Until_The_Shell_Is_Released()
    {
        // Arrange
        var module = JSInterop.SetupModule(BrowserModule.ModulePath);
        var keeper = module.SetupModule(invocation => invocation.Identifier == "keepFocus");
        keeper.SetupVoid("stop").SetVoidResult();
        var cut = RenderShellAt(NavEntries.Home);

        // Act
        await cut.Instance.DisposeAsync();

        // Assert
        module.Invocations["keepFocus"].Should().ContainSingle();
        keeper.Invocations["stop"].Should().ContainSingle();
    }

    [Fact]
    public void Given_A_Page_Below_An_Entry_Only_That_Entry_Is_Current()
    {
        // Act
        var cut = RenderShellAt("/jobs/42");

        // Assert
        cut.Find(".shell-sidebar [aria-current=page]").GetAttribute("href").Should().Be("/jobs");
        cut.FindAll(".shell-sidebar [aria-current=page]").Should().ContainSingle();
    }

    [Fact]
    public void Shows_The_Icon_With_The_Name_Crawlstone()
    {
        // Act
        var cut = RenderShellAt(NavEntries.Home);

        // Assert
        cut.Find(".shell-sidebar .shell-home .logo").GetAttribute("data-kind").Should().Be("icon");
        cut.Find(".shell-sidebar .shell-home").TextContent.Trim().Should().Be("Crawlstone");
    }

    [Fact]
    public async Task Given_The_Toggle_Is_Pressed_The_Sidebar_Collapses_And_Keeps_Its_Way_Home()
    {
        // Arrange
        var cut = RenderShellAt(NavEntries.Home);

        // Act
        await cut.Find(".shell-fold").ClickAsync(new MouseEventArgs());

        // Assert
        cut.Find(".shell-fold").GetAttribute("aria-expanded").Should().Be("false");
        cut.Find(".shell-sidebar").GetAttribute("data-state").Should().Be("collapsed");
        cut.Find(".shell-sidebar").Id.Should().Be(cut.Find(".shell-fold").GetAttribute("aria-controls"));

        cut.Find(".shell-sidebar .shell-home .logo").GetAttribute("data-kind").Should().Be("icon");
        cut.Find(".shell-sidebar .shell-home").TextContent.Trim().Should().Be("Crawlstone");
    }

    [Fact]
    public async Task Given_A_Folded_Sidebar_The_Toggle_Unfolds_It()
    {
        // Arrange
        var cut = RenderShellAt(NavEntries.Home);
        await cut.Find(".shell-fold").ClickAsync(new MouseEventArgs());

        // Act
        await cut.Find(".shell-fold").ClickAsync(new MouseEventArgs());

        // Assert
        cut.Find(".shell-sidebar").GetAttribute("data-state").Should().Be("expanded");
        cut.Find(".shell-fold").GetAttribute("aria-expanded").Should().Be("true");
    }

    [Fact]
    public void Shows_Who_Is_Signed_In()
    {
        // Act
        var cut = RenderShellAt(NavEntries.Home);

        // Assert
        cut.Find(".shell-user").TextContent.Should().Be(UserName);
    }

    [Fact]
    public void Given_A_Page_Below_An_Entry_The_Trail_Leads_Back_To_The_Entry()
    {
        // Act
        var cut = RenderShellAt("/jobs/42", builder => AddHeader(builder, "Crawl of docs.example"));

        // Assert
        TrailOf(cut).Should().Equal("Jobs", "Crawl of docs.example");
        cut.Find(".shell-breadcrumbs a").GetAttribute("href").Should().Be("/jobs");
    }

    [Fact]
    public void Given_A_Section_Under_The_Heading_Of_Its_Entry_The_Trail_Says_The_Sections_Name()
    {
        // Act
        var cut = RenderShellAt("/settings/fetching", builder => AddHeader(builder, "Settings", crumb: "Fetching"));

        // Assert
        TrailOf(cut).Should().Equal("Settings", "Fetching");
    }

    [Fact]
    public void Given_A_Page_Without_An_Entry_The_Top_Bar_Shows_Its_Heading()
    {
        // Act
        var cut = RenderShellAt("/nowhere", builder => AddHeader(builder, "Page not found"));

        // Assert
        cut.Find(".shell-breadcrumbs li").TextContent.Trim().Should().Be("Page not found");
    }

    [Theory]
    [InlineData("/settings/sign-in", "/account", "Account")]
    [InlineData("/account", "/settings/sign-in", "Settings", "Account")]
    public void Given_A_Way_Between_Pages_With_And_Without_An_Entry_The_Trail_Follows(
        string from, string to, params string[] trail)
    {
        // Arrange
        var cut = RenderShellAt(from, builder => AddHeader(builder, "Account"));

        // Act
        Services.GetRequiredService<NavigationManager>().NavigateTo(to);
        cut.Render();

        // Assert
        TrailOf(cut).Should().Equal(trail);
    }

    [Fact]
    public void Shows_The_Pages_In_Groups_That_Say_What_They_Are_For()
    {
        // Act
        var cut = RenderShellAt(NavEntries.Home);

        // Assert
        cut.FindAll(".shell-sidebar .sidebar-group-heading")
            .Select(heading => heading.TextContent)
            .Should()
            .Equal("Build", "Monitor", "Manage");
        cut.FindAll(".shell-sidebar .sidebar-group:last-child a")
            .Select(link => link.GetAttribute("href"))
            .Should()
            .Equal("/proxies", "/settings", "/audit-log");
    }

    [Fact]
    public void Offers_The_Commands_With_Their_Key()
    {
        // Act
        var cut = RenderShellAt(NavEntries.Home);

        // Assert
        cut.Find(".command-button").GetAttribute("aria-keyshortcuts").Should().Be("Control+K");
    }

    [Fact]
    public void Given_A_Page_That_Throws_The_Shell_Stays_And_Offers_Another_Try()
    {
        // Arrange
        RenderFragment failing = _ => throw new InvalidOperationException(Data.Overlays.Paragraph);

        // Act
        var cut = Render<ShellLayout>(layout => layout
            .Add(shell => shell.Body, failing)
            .AddCascadingValue(Theme.System));

        // Assert
        cut.Find("main [role=alert] button").TextContent.Trim().Should().Be("Try again");
        cut.FindAll(".shell-sidebar a").Should().NotBeEmpty();
    }

    private static IEnumerable<string> TrailOf(IRenderedComponent<IComponent> cut) =>
        cut
            .FindAll(".shell-breadcrumbs li")
            .Select(item => item.TextContent.Trim());

    private static void AddHeader(RenderTreeBuilder builder, string title, string? crumb = null)
    {
        builder.OpenComponent<PageHeader>(0);
        builder.AddComponentParameter(1, nameof(PageHeader.Title), title);
        builder.AddComponentParameter(2, nameof(PageHeader.Crumb), crumb);
        builder.CloseComponent();
    }
}
