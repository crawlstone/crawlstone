using System.Globalization;
using Crawlstone.Components.Ui.Navigation;
using Crawlstone.Components.Ui.Primitives;
using Crawlstone.Tests.Components.Ui.Navigation.Support;

namespace Crawlstone.Tests.Components.Ui.Navigation;

public class SidebarItemTests : NavigationTestBase
{
    [Fact]
    public void Renders_A_List_Item_Linking_To_Its_Page_With_Its_Icon_And_Label()
    {
        // Act
        var cut = Render<SidebarItem>(parameters => parameters.Showing(Navigation.GroupLinks[0]));

        // Assert
        cut.Find("li > a").GetAttribute("href").Should().Be(Navigation.GroupLinks[0].Href);
        cut.Find("li > a").HasAttribute("aria-current").Should().BeFalse();
        cut.Find("li > a").HasAttribute("title").Should().BeFalse();

        cut.Find("li > a > svg").GetAttribute("data-icon").Should().Be(Navigation.GroupLinks[0].IconSlug);
        cut.Find("li > a > svg").GetAttribute("aria-hidden").Should().Be("true");

        cut.Find(".sidebar-item-label").TextContent.Should().Be(Navigation.GroupLinks[0].Label);
    }

    [Fact]
    public void Given_Active_It_Is_The_Current_Page()
    {
        // Act
        var cut = Render<SidebarItem>(parameters => parameters
            .Showing(Navigation.GroupLinks[0])
            .Add(item => item.Active, true));

        // Assert
        cut.Find("a").GetAttribute("aria-current").Should().Be("page");
    }

    [Fact]
    public void Given_A_Count_It_Follows_The_Label()
    {
        // Act
        var cut = Render<SidebarItem>(parameters => parameters
            .Showing(Navigation.GroupLinks[0])
            .Add(item => item.Count, Navigation.Count));

        // Assert
        cut.Find(".sidebar-item-label + .sidebar-item-count").TextContent.Should().Be($"{Navigation.Count}");

        cut.Find("a").TextContent.Trim().Should().Be(Navigation.LabelWithCount);
    }

    [Fact]
    public void Given_A_Status_A_Dot_Named_By_Its_Label_Follows()
    {
        // Act
        var cut = Render<SidebarItem>(parameters => parameters
            .Showing(Navigation.GroupLinks[0])
            .Add(item => item.Status, Navigation.StatusTone)
            .Add(item => item.StatusLabel, Navigation.StatusLabel));

        // Assert
        cut.Find(".status-dot").GetAttribute("data-tone").Should().Be(Navigation.StatusTone.DataValue);
        cut.Find(".status-dot").GetAttribute("role").Should().Be("img");
        cut.Find(".status-dot").GetAttribute("aria-label").Should().Be(Navigation.StatusLabel);
    }

    [Fact]
    public void Given_Neither_Count_Nor_Status_Only_Icon_And_Label_Show()
    {
        // Act
        var cut = Render<SidebarItem>(parameters => parameters.Showing(Navigation.GroupLinks[0]));

        // Assert
        cut.FindAll(".sidebar-item-count").Should().BeEmpty();
        cut.FindAll(".status-dot").Should().BeEmpty();
    }

    [Fact]
    public void Given_A_Collapsed_Sidebar_Label_And_Count_Are_For_Screen_Readers_Only()
    {
        // Act
        var cut = RenderCollapsedWithCount();

        // Assert
        cut.Find(".sidebar-item-link").TextContent.Trim().Should().Be(Navigation.LabelWithCount);

        cut.FindAll(".sidebar-item-link span").Should().AllSatisfy(text => text.ClassName.Should().Be("sr-only"));
    }

    [Fact]
    public void Given_A_Collapsed_Sidebar_A_Tooltip_Names_The_Icon_On_Hover_And_Keyboard_Focus()
    {
        // Act
        var cut = RenderCollapsedWithCount();

        // Assert
        cut
            .Find(".tooltip > .sidebar-item-link + [role=tooltip]")
            .TextContent
            .Trim()
            .Should()
            .Be(Navigation.GroupLinks[0].Label);
        cut.Find(".sidebar-item-link").HasAttribute("title").Should().BeFalse();
    }

    [Fact]
    public void Given_A_Collapsed_Sidebar_The_Tooltip_Repeats_No_Name_As_A_Description()
    {
        // Act
        var cut = RenderCollapsedWithCount();

        // Assert
        cut.Find(".sidebar-item-link").HasAttribute("aria-describedby").Should().BeFalse();
    }

    [Fact]
    public void Given_An_Expanded_Sidebar_The_Label_Shows_And_No_Tooltip_Does()
    {
        // Act
        var cut = Render<SidebarItem>(parameters => parameters.Showing(Navigation.GroupLinks[0]));

        // Assert
        cut.Find(".sidebar-item-label").TextContent.Should().Be(Navigation.GroupLinks[0].Label);
        cut.FindAll(".tooltip").Should().BeEmpty();
    }

    [Fact]
    public void Given_A_Count_Past_A_Thousand_It_Groups_The_Digits_As_The_Culture_Does()
    {
        // Arrange
        var expected = Navigation.LargeCount.ToString("N0", CultureInfo.CurrentCulture);

        // Act
        var cut = Render<SidebarItem>(parameters => parameters
            .Showing(Navigation.GroupLinks[0])
            .Add(item => item.Count, Navigation.LargeCount));

        // Assert
        cut.Find(".sidebar-item-count").TextContent.Should().Be(expected);
    }

    [Fact]
    public void Given_A_Class_And_Attributes_They_Land_On_Its_List_Item()
    {
        // Act
        var cut = Render<SidebarItem>(parameters => parameters
            .Showing(Navigation.GroupLinks[0])
            .Add(item => item.Class, Navigation.ExtraClass)
            .AddUnmatched("data-testid", Navigation.TestId));

        // Assert
        cut.Find("li").ClassList.Should().Equal("sidebar-item", Navigation.ExtraClass);
        cut.Find("li").GetAttribute("data-testid").Should().Be(Navigation.TestId);
    }

    // The first link with the catalog's count, in a collapsed sidebar
    private IRenderedComponent<Sidebar> RenderCollapsedWithCount() =>
        Render<Sidebar>(parameters => parameters
            .Add(sidebar => sidebar.Label, Navigation.SidebarLabel)
            .Add(sidebar => sidebar.Collapsed, true)
            .AddChildContent<SidebarGroup>(group => group
                .AddChildContent<SidebarItem>(item => item
                    .Showing(Navigation.GroupLinks[0])
                    .Add(part => part.Count, Navigation.Count))));
}
