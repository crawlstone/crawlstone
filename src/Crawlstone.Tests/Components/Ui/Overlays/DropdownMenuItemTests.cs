using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Crawlstone.Components.Ui.Overlays;
using Crawlstone.Components.Ui.Primitives;
using Crawlstone.Tests.Components.Ui.Overlays.Support;

namespace Crawlstone.Tests.Components.Ui.Overlays;

public class DropdownMenuItemTests : OverlaysTestBase
{
    [Fact]
    public void Renders_A_Menu_Item_With_Its_Text_Outside_The_Tab_Order()
    {
        // Act
        var cut = RenderMenuWithItem(new DropdownMenuItem(Overlays.MenuActions[0]));

        // Assert
        cut.Find("[role=menuitem]").GetAttribute("tabindex").Should().Be("-1");
        cut.Find("[role=menuitem]").HasAttribute("aria-disabled").Should().BeFalse();
        cut.Find("[role=menuitem]").HasAttribute("data-variant").Should().BeFalse();
        cut.Find("[role=menuitem]").TextContent.Trim().Should().Be(Overlays.MenuActions[0]);
        cut.Find("[role=menuitem]").QuerySelectorAll("svg, kbd").Should().BeEmpty();
    }

    [Fact]
    public void Given_An_Icon_It_Shows_It_Before_The_Text()
    {
        // Act
        var cut = RenderMenuWithItem(new DropdownMenuItem(Overlays.MenuActions[0], Icon: Overlays.ItemIcon));

        // Assert
        cut
            .Find("[role=menuitem] > svg:first-child")
            .GetAttribute("data-icon")
            .Should()
            .Be(Overlays.ItemIcon.DataValue);
        cut.Find("[role=menuitem] > svg").GetAttribute("aria-hidden").Should().Be("true");
    }

    [Fact]
    public void Given_A_Shortcut_It_Shows_Each_Key_As_A_Key_Cap_After_The_Text()
    {
        // Act
        var item = new DropdownMenuItem(Overlays.MenuActions[0], Shortcut: Overlays.Shortcut.Text);
        var cut = RenderMenuWithItem(item);

        // Assert
        cut.FindAll("[role=menuitem] kbd > kbd").Select(key => key.TextContent).Should().Equal(Overlays.Shortcut.Keys);
        cut.Find(".dropdown-menu-item-text").TextContent.Should().Be(Overlays.MenuActions[0]);
    }

    [Fact]
    public void Given_Disabled_It_Says_So()
    {
        // Act
        var cut = RenderMenuWithItem(new DropdownMenuItem(Overlays.MenuActions[0], Disabled: true));

        // Assert
        cut.Find("[role=menuitem]").GetAttribute("aria-disabled").Should().Be("true");
    }

    [Fact]
    public async Task Given_Disabled_A_Click_Selects_Nothing()
    {
        // Arrange
        var selected = 0;

        var cut = RenderMenuOnPage(page =>
        [
            new DropdownMenuItem(Overlays.MenuActions[0], Disabled: true, OnSelect: page.Selecting(() => selected++))
        ]);

        // Act
        await cut.Find("[role=menuitem]").ClickAsync(new MouseEventArgs());

        // Assert
        selected.Should().Be(0);
        Overlay.VerifyNotInvoke("hidePopover");
    }

    [Fact]
    public void Given_Destructive_It_Sets_The_Destructive_Variant()
    {
        // Act
        var item = new DropdownMenuItem(Overlays.MenuActions[0], Icon: Overlays.ItemIcon, Destructive: true);
        var cut = RenderMenuWithItem(item);

        // Assert
        cut.Find("[role=menuitem]").GetAttribute("data-variant").Should().Be("destructive");
    }

    [Fact]
    public void Given_Two_Items_Of_One_Text_Each_Takes_Its_Own_Place()
    {
        // Act
        var cut = RenderMenu(MenuItems([Overlays.MenuActions[0], Overlays.MenuActions[0]]));

        // Assert
        cut.FindAll("[role=menuitem]").Should().HaveCount(2);
    }
}
