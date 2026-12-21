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
}
