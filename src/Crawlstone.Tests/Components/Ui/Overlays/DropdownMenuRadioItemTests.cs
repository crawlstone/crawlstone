using Microsoft.AspNetCore.Components.Web;
using Crawlstone.Tests.Components.Ui.Overlays.Support;

namespace Crawlstone.Tests.Components.Ui.Overlays;

public class DropdownMenuRadioItemTests : OverlaysTestBase
{
    [Fact]
    public void Renders_Menuitemradios_Whose_Aria_Checked_Names_The_Choice_In_Effect()
    {
        // Act
        var cut = RenderMenuOnPage(page => RadioItems(Overlays.MenuChoices, checkedIndex: 1, page, _ => { }));

        // Assert
        cut
            .FindAll("[role=menuitemradio]")
            .Select(item => item.GetAttribute("aria-checked"))
            .Should()
            .Equal("false", "true", "false");
    }

    [Fact]
    public void Given_The_Checked_Choice_Only_It_Shows_The_Check_Hidden_From_Screen_Readers()
    {
        // Act
        var cut = RenderMenuOnPage(page => RadioItems(Overlays.MenuChoices, checkedIndex: 1, page, _ => { }));

        // Assert
        cut
            .FindAll(".dropdown-menu-item-indicator")
            .Select(indicator => indicator.QuerySelectorAll("svg").Length)
            .Should()
            .Equal(0, 1, 0);

        cut.Find(".dropdown-menu-item-indicator svg").GetAttribute("aria-hidden").Should().Be("true");
    }

    [Fact]
    public async Task Given_Enter_On_A_Choice_It_Selects_That_Choice_And_Closes()
    {
        // Arrange
        var selected = new List<string>();
        var cut = RenderMenuOnPage(page => RadioItems(Overlays.MenuChoices, checkedIndex: 0, page, selected.Add));

        await cut.Find("button").KeyDownAsync(Key.Up);

        // Act
        await cut.Find("[role=menu]").KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });

        // Assert
        selected.Should().Equal(Overlays.MenuChoices[^1]);
        cut.Instance.OpenChanges.Should().Equal(true, false);
    }

    [Fact]
    public async Task Given_Items_Before_The_Choices_The_Arrows_Walk_On_Into_The_Choices()
    {
        // Arrange
        var cut = RenderMenuOnPage(page => MenuContent(
            MenuItems(Overlays.MenuActions),
            Separator(),
            RadioItems(Overlays.MenuChoices, checkedIndex: 0, page, _ => { })));

        var firstChoice = cut.FindAll("[role=menuitemradio]")[0].ReferenceId;
        await cut.Find("button").KeyDownAsync(Key.Up);
        await cut.Find("[role=menu]").KeyDownAsync(Key.Home);

        // Act
        for (var step = 0; step < Overlays.MenuActions.Count; step++)
        {
            await cut.Find("[role=menu]").KeyDownAsync(Key.Down);
        }

        // Assert
        JSInterop.Assert.LastFocusOn(firstChoice);
    }
}
