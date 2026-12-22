using Flint.Components.Shell.Navigation;
using Flint.Tests.Components.Shell.Support;

namespace Flint.Tests.Components.Shell;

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
    public void Given_A_Page_Below_An_Entry_Only_That_Entry_Is_Current()
    {
        // Act
        var cut = RenderShellAt("/jobs/42");

        // Assert
        cut.Find(".shell-sidebar [aria-current=page]").GetAttribute("href").Should().Be("/jobs");
        cut.FindAll(".shell-sidebar [aria-current=page]").Should().ContainSingle();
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
        var cut = RenderShellAt("/jobs/42");

        // Assert
        cut.FindAll(".shell-breadcrumbs li").Select(item => item.TextContent.Trim()).Should().Equal("Jobs", "Details");
        cut.Find(".shell-breadcrumbs a").GetAttribute("href").Should().Be("/jobs");
    }

    [Fact]
    public void Shows_The_Configuration_Pages_In_A_Group_Of_Their_Own()
    {
        // Act
        var cut = RenderShellAt(NavEntries.Home);

        // Assert
        cut.FindAll(".shell-sidebar .nav-configuration a")
            .Select(link => link.GetAttribute("href"))
            .Should()
            .Equal("/api-keys", "/proxies", "/settings", "/audit-log");
    }

    [Fact]
    public void Offers_The_Commands_With_Their_Key()
    {
        // Act
        var cut = RenderShellAt(NavEntries.Home);

        // Assert
        cut.Find(".shell-command").GetAttribute("aria-keyshortcuts").Should().Be("Control+K");
    }
}
