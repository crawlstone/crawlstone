using Crawlstone.Components.Ui.Navigation;
using Crawlstone.Tests.Components.Ui.Navigation.Support;

namespace Crawlstone.Tests.Components.Ui.Navigation;

public class SidebarGroupTests : NavigationTestBase
{
    [Fact]
    public void Given_A_Heading_It_Shows_It_And_Names_Its_List_By_It()
    {
        // Act
        var cut = Render<SidebarGroup>(parameters => parameters
            .Add(group => group.Heading, Navigation.GroupHeading)
            .Holding(Navigation.GroupLinks));

        // Assert
        cut.Find(".sidebar-group-heading").TextContent.Should().Be(Navigation.GroupHeading);

        cut.Find("ul").GetAttribute("aria-labelledby").Should().Be(cut.Find(".sidebar-group-heading").Id);
        cut.FindAll("ul > li").Should().HaveCount(Navigation.GroupLinks.Count);
    }

    [Fact]
    public void Given_No_Heading_The_List_Stands_Unnamed()
    {
        // Act
        var cut = Render<SidebarGroup>(parameters => parameters.Holding(Navigation.GroupLinks));

        // Assert
        cut.FindAll(".sidebar-group-heading").Should().BeEmpty();

        cut.Find("ul").HasAttribute("aria-labelledby").Should().BeFalse();
    }

    [Fact]
    public void Given_A_Collapsed_Sidebar_The_Heading_Still_Names_The_List_For_Screen_Readers()
    {
        // Act
        var cut = Render<Sidebar>(parameters => parameters
            .Add(sidebar => sidebar.Label, Navigation.SidebarLabel)
            .Add(sidebar => sidebar.Collapsed, true)
            .AddChildContent<SidebarGroup>(group => group
                .Add(part => part.Heading, Navigation.GroupHeading)
                .Holding(Navigation.GroupLinks)));

        // Assert
        cut.Find(".sidebar-group > div").ClassName.Should().Be("sr-only");
        cut.Find(".sidebar-group > div").TextContent.Should().Be(Navigation.GroupHeading);

        cut.Find("ul").GetAttribute("aria-labelledby").Should().Be(cut.Find(".sidebar-group > div").Id);
    }

    [Fact]
    public void Given_A_Class_And_Attributes_They_Land_On_The_Root()
    {
        // Act
        var cut = Render<SidebarGroup>(parameters => parameters
            .Add(group => group.Class, Navigation.ExtraClass)
            .AddUnmatched("data-testid", Navigation.TestId)
            .Holding(Navigation.GroupLinks));

        // Assert
        cut.Find(".sidebar-group").ClassList.Should().Equal("sidebar-group", Navigation.ExtraClass);
        cut.Find(".sidebar-group").GetAttribute("data-testid").Should().Be(Navigation.TestId);
    }
}
