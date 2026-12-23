using Crawlstone.Components.Ui.Overlays;
using Crawlstone.Tests.Components.Ui.Overlays.Support;

namespace Crawlstone.Tests.Components.Ui.Overlays;

public class DropdownMenuLabelTests : OverlaysTestBase
{
    [Fact]
    public void Renders_Its_Text_As_A_Heading_The_Arrows_Pass_Over()
    {
        // Act
        var cut = RenderMenu(Label(Overlays.MenuLabel));

        // Assert
        cut.Find(".dropdown-menu-label").TextContent.Should().Be(Overlays.MenuLabel);
        cut.Find(".dropdown-menu-label").HasAttribute("role").Should().BeFalse();
        cut.Find(".dropdown-menu-label").HasAttribute("tabindex").Should().BeFalse();
    }

    [Fact]
    public void Given_A_Detail_It_Shows_As_A_Muted_Second_Line_Under_The_Text()
    {
        // Act
        var cut = RenderMenu([new DropdownMenuLabel(Overlays.MenuLabel, Detail: Overlays.MenuLabelDetail)]);

        // Assert
        cut.Find(".dropdown-menu-label > span:first-child").TextContent.Should().Be(Overlays.MenuLabel);
        cut.Find(".dropdown-menu-label-detail").TextContent.Should().Be(Overlays.MenuLabelDetail);
    }

    [Fact]
    public void Given_No_Detail_It_Shows_One_Line()
    {
        // Act
        var cut = RenderMenu(Label(Overlays.MenuLabel));

        // Assert
        cut.FindAll(".dropdown-menu-label-detail").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_It_Heads_The_Items_The_Menu_Opens_On_The_First_Item_Below_It()
    {
        // Arrange
        var cut = RenderMenu(MenuContent(Label(Overlays.MenuLabel), MenuItems(Overlays.MenuActions)));
        var items = cut.FindAll("[role=menuitem]").Select(item => item.ReferenceId).ToList();

        // Act
        await cut.Find("button").KeyDownAsync(Key.Down);

        // Assert
        JSInterop.Assert.LastFocusOn(items[0]);
    }
}
