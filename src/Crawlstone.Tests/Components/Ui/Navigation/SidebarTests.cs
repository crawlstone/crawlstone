using Crawlstone.Components.Ui.Navigation;
using Crawlstone.Tests.Components.Ui.Navigation.Support;

namespace Crawlstone.Tests.Components.Ui.Navigation;

public class SidebarTests : NavigationTestBase
{
    [Fact]
    public void Renders_An_Expanded_Navigation_Landmark_Named_By_Its_Label()
    {
        // Act
        var cut = RenderSidebar();

        // Assert
        cut.Find("nav").GetAttribute("aria-label").Should().Be(Navigation.SidebarLabel);
        cut.Find("nav").GetAttribute("data-state").Should().Be("expanded");

        cut.ItemLabels().Should().Equal(Navigation.GroupLinks.Select(link => link.Label));
    }

    [Fact]
    public void Renders_A_Toggle_That_Controls_The_Content_And_Says_It_Is_Expanded()
    {
        // Act
        var cut = RenderSidebar();

        // Assert
        cut.Toggle().GetAttribute("aria-label").Should().Be("Toggle sidebar");
        cut.Toggle().GetAttribute("aria-expanded").Should().Be("true");
        cut.Toggle().GetAttribute("aria-controls").Should().Be(cut.Find(".sidebar-content").Id);
        cut.Toggle().QuerySelector("svg")!.GetAttribute("data-icon").Should().Be("panel-left-close");
    }

    [Fact]
    public async Task Given_A_Click_On_The_Toggle_It_Collapses_And_Raises_CollapsedChanged()
    {
        // Arrange
        var changes = new List<bool>();
        var cut = RenderSidebar(parameters => parameters.Add(sidebar => sidebar.CollapsedChanged, changes.Add));

        // Act
        await cut.ToggleAsync();

        // Assert
        changes.Should().Equal(true);

        cut.Find("nav").GetAttribute("data-state").Should().Be("collapsed");

        cut.Toggle().GetAttribute("aria-expanded").Should().Be("false");
        cut.Toggle().QuerySelector("svg")!.GetAttribute("data-icon").Should().Be("panel-left");
    }

    [Fact]
    public async Task Given_Collapsed_A_Click_On_The_Toggle_Expands_It()
    {
        // Arrange
        var changes = new List<bool>();

        var cut = RenderSidebar(parameters => parameters
            .Add(sidebar => sidebar.Collapsed, true)
            .Add(sidebar => sidebar.CollapsedChanged, changes.Add));

        // Act
        await cut.ToggleAsync();

        // Assert
        changes.Should().Equal(false);

        cut.Find("nav").GetAttribute("data-state").Should().Be("expanded");
    }

    [Fact]
    public void Given_Collapsed_The_Items_Keep_Their_Labels_For_Screen_Readers()
    {
        // Act
        var cut = RenderSidebar(parameters => parameters.Add(sidebar => sidebar.Collapsed, true));

        // Assert
        cut.ItemLabels().Should().Equal(Navigation.GroupLinks.Select(link => link.Label));

        cut.FindAll(".sidebar-item-link span").Should().AllSatisfy(label => label.ClassName.Should().Be("sr-only"));
    }

    [Fact]
    public void Given_A_Header_It_Shows_Beside_The_Toggle()
    {
        // Act
        var cut = RenderSidebar(parameters => parameters.Add(sidebar => sidebar.Header, Navigation.Workspace));

        // Assert
        cut.Find(".sidebar-header-content").TextContent.Should().Be(Navigation.Workspace);
    }

    [Fact]
    public void Given_Collapsed_The_Header_Gives_Way_To_The_Toggle()
    {
        // Act
        var cut = RenderSidebar(parameters => parameters
            .Add(sidebar => sidebar.Collapsed, true)
            .Add(sidebar => sidebar.Header, Navigation.Workspace));

        // Assert
        cut.FindAll(".sidebar-header-content").Should().BeEmpty();
    }

    [Fact]
    public void Given_Collapsed_The_Collapsed_Header_Shows_Above_The_Toggle()
    {
        // Act
        var cut = RenderSidebar(parameters => parameters
            .Add(sidebar => sidebar.Collapsed, true)
            .Add(sidebar => sidebar.CollapsedHeader, Text(Navigation.Workspace)));

        // Assert
        cut.Find(".sidebar-header").TextContent.Trim().Should().Be(Navigation.Workspace);
    }

    [Fact]
    public void Given_A_Footer_It_Stays_While_Collapsed()
    {
        // Act
        var cut = RenderSidebar(parameters => parameters
            .Add(sidebar => sidebar.Collapsed, true)
            .Add(sidebar => sidebar.Footer, Navigation.Workspace));

        // Assert
        cut.Find(".sidebar-footer").TextContent.Should().Be(Navigation.Workspace);
    }

    [Fact]
    public void Given_Collapsed_From_The_Parent_The_Items_Follow()
    {
        // Arrange
        var cut = RenderSidebar();

        // Act
        cut.Render(parameters => parameters.Add(sidebar => sidebar.Collapsed, true));

        // Assert
        cut.Find(".sidebar-item [role=tooltip]").TextContent.Trim().Should().Be(Navigation.GroupLinks[0].Label);
    }

    [Fact]
    public void Given_Many_Items_Every_One_Is_Listed()
    {
        // Act
        var cut = Render<Sidebar>(parameters => parameters
            .Add(sidebar => sidebar.Label, Navigation.SidebarLabel)
            .AddChildContent<SidebarGroup>(group => group.Holding(Navigation.ManyLinks))
            .AddChildContent<SidebarGroup>(group => group.Holding(Navigation.GroupLinks)));

        // Assert
        cut.ItemLabels().Should().HaveCount(Navigation.ManyLinks.Count + Navigation.GroupLinks.Count);
    }

    [Fact]
    public void Given_A_Class_And_Attributes_They_Land_On_The_Landmark()
    {
        // Act
        var cut = RenderSidebar(parameters => parameters
            .Add(sidebar => sidebar.Class, Navigation.ExtraClass)
            .AddUnmatched("data-testid", Navigation.TestId));

        // Assert
        cut.Find("nav").ClassList.Should().Equal("sidebar", Navigation.ExtraClass);
        cut.Find("nav").GetAttribute("data-testid").Should().Be(Navigation.TestId);
    }
}
