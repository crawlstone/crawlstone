using Crawlstone.Tests.Components.Ui.Overlays.Support;

namespace Crawlstone.Tests.Components.Ui.Overlays;

public class DropdownMenuSeparatorTests : OverlaysTestBase
{
    [Fact]
    public void Renders_A_Separator_Outside_The_Tab_Order()
    {
        // Act
        var cut = RenderMenu(Separator());

        // Assert
        cut.Find(".dropdown-menu-separator").GetAttribute("role").Should().Be("separator");
        cut.Find(".dropdown-menu-separator").HasAttribute("tabindex").Should().BeFalse();
        cut.Find(".dropdown-menu-separator").ChildElementCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_It_Parts_Two_Items_ArrowDown_Moves_From_One_To_The_Other()
    {
        // Arrange
        var cut = RenderMenu(MenuContent(
            MenuItems([Overlays.MenuActions[0]]),
            Separator(),
            MenuItems([Overlays.MenuActions[1]])));

        var items = cut.FindAll("[role=menuitem]").Select(item => item.ReferenceId).ToList();

        await cut.Find("button").KeyDownAsync(Key.Down);

        // Act
        await cut.Find("[role=menu]").KeyDownAsync(Key.Down);

        // Assert
        JSInterop.Assert.LastFocusOn(items[1]);
    }
}
