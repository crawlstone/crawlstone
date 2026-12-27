using Crawlstone.Ui.Navigation.Sidebars;
using Crawlstone.Ui.Tests.Navigation.Support;

namespace Crawlstone.Ui.Tests.Navigation.Sidebars;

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
    public void Given_Collapsed_The_Items_Keep_Their_Labels_For_Screen_Readers()
    {
        // Act
        var cut = RenderSidebar(parameters => parameters.Add(sidebar => sidebar.Collapsed, true));

        // Assert
        cut.ItemLabels().Should().Equal(Navigation.GroupLinks.Select(link => link.Label));
        cut.Find("nav").GetAttribute("data-state").Should().Be("collapsed");
    }

    [Fact]
    public void Given_A_Header_It_Shows_Above_The_Items_In_Both_States()
    {
        // Act
        var cut = RenderSidebar(parameters => parameters.Add(sidebar => sidebar.Header, Navigation.Workspace));
        var expanded = cut.Find(".sidebar-header").TextContent;
        cut.Render(parameters => parameters.Add(sidebar => sidebar.Collapsed, true));

        // Assert
        expanded.Should().Be(Navigation.Workspace);
        cut.Find(".sidebar-header").TextContent.Should().Be(Navigation.Workspace);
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
