using Microsoft.AspNetCore.Components.Web;
using Flint.Components.Ui.Foundations;
using Flint.Components.Ui.Overlays;
using Flint.Components.Ui.Primitives;
using Flint.Tests.Components.Ui.Overlays.Support;

namespace Flint.Tests.Components.Ui.Overlays;

public class CommandItemTests : OverlaysTestBase
{
    [Fact]
    public void Renders_An_Option_With_Its_Text()
    {
        // Act
        var cut = RenderPalette(CommandItems(Overlays.PaletteCommands));

        // Assert
        cut.Find("[role=option]").Id.Should().NotBeNullOrEmpty();
        cut
            .Find("[role=option]")
            .QuerySelector(".command-item-text")!
            .TextContent
            .Should()
            .Be(Overlays.PaletteCommands[0].Text);
        cut.Find("[role=option]").HasAttribute("aria-disabled").Should().BeFalse();
        cut.Find("[role=option]").QuerySelector("svg").Should().BeNull();
        cut.Find("[role=option]").QuerySelector("kbd").Should().BeNull();
    }

    [Fact]
    public void Given_An_Icon_It_Shows_It_Before_The_Text()
    {
        // Act
        var cut = RenderPalette([new CommandItem(Overlays.PaletteCommands[0].Text, Icon: Overlays.ItemIcon)]);

        // Assert
        cut.Find("[role=option] > svg:first-child").GetAttribute("data-icon").Should().Be(Overlays.ItemIcon.DataValue);
    }

    [Fact]
    public void Given_A_Shortcut_It_Shows_Its_Keys_As_Key_Caps()
    {
        // Act
        var command = new CommandItem(Overlays.PaletteCommands[0].Text, Shortcut: Overlays.Shortcut.Text);
        var cut = RenderPalette([command]);

        // Assert
        cut.FindAll("[role=option] kbd kbd").Select(key => key.TextContent).Should().Equal(Overlays.Shortcut.Keys);
    }

    [Fact]
    public void Given_A_Set_Of_Choices_The_One_In_Effect_Is_Checked_Before_Its_Icon()
    {
        // Arrange
        CommandEntry[] choices =
        [
            new CommandItem(Overlays.MenuChoices[0], Icon: Overlays.ItemIcon, Checked: false),
            new CommandItem(Overlays.MenuChoices[1], Icon: Overlays.ItemIcon, Checked: true)
        ];

        // Act
        var cut = RenderPalette(choices);
        var options = cut.FindAll("[role=option]");

        // Assert
        options[0].GetAttribute("aria-checked").Should().Be("false");
        options[0].QuerySelector(".command-item-indicator")!.QuerySelector("svg").Should().BeNull();

        options[1].GetAttribute("aria-checked").Should().Be("true");
        options[1].QuerySelector(".command-item-indicator > svg")!.GetAttribute("data-icon").Should().Be("check");
        options[1].Children[1].GetAttribute("data-icon").Should().Be(Overlays.ItemIcon.DataValue);
    }

    [Fact]
    public void Given_A_Plain_Command_It_Has_No_Check_Slot_And_No_Checked_State()
    {
        // Act
        var cut = RenderPalette(CommandItems(Overlays.PaletteCommands));

        // Assert
        cut.FindAll(".command-item-indicator").Should().BeEmpty();
        cut.Find("[role=option]").HasAttribute("aria-checked").Should().BeFalse();
    }

    [Fact]
    public void Given_Disabled_It_Is_Marked_Disabled()
    {
        // Act
        var cut = RenderPalette(CommandItems(Overlays.PaletteCommands, disabledIndex: 0));

        // Assert
        cut.Find("[role=option]").GetAttribute("aria-disabled").Should().Be("true");
    }

    [Fact]
    public async Task Given_A_Click_It_Closes_The_Palette_And_Runs()
    {
        // Arrange
        var runs = 0;
        var cut = RenderPaletteOnPage(page => RunnableCommand(Overlays.PaletteCommands[0].Text, page, () => runs++));

        // Act
        await cut.Find("[role=option]").ClickAsync(new MouseEventArgs());

        // Assert
        runs.Should().Be(1);
        Overlay.VerifyInvoke("close");
    }

    [Fact]
    public async Task Given_A_Click_On_A_Disabled_Command_Nothing_Runs()
    {
        // Arrange
        var cut = RenderPalette(CommandItems(Overlays.PaletteCommands, disabledIndex: 0));

        // Act
        await cut.Find("[role=option]").ClickAsync(new MouseEventArgs());

        // Assert
        Overlay.VerifyNotInvoke("close");
    }

    [Fact]
    public async Task Given_A_Mouse_Over_It_It_Becomes_The_Active_Command()
    {
        // Arrange
        var cut = RenderPalette(CommandItems(Overlays.PaletteCommands));

        // Act
        await cut.FindAll("[role=option]")[2].PointerMoveAsync(new PointerEventArgs { PointerType = "mouse" });

        // Assert
        cut.ActiveId.Should().Be(cut.OptionId(2));
        cut.FindAll("[role=option]")[2].GetAttribute("aria-selected").Should().Be("true");
        cut.Find("[role=listbox]").GetAttribute("data-navigation").Should().Be("pointer");
    }

    [Fact]
    public async Task Given_A_Touch_Over_It_The_Active_Command_Stays()
    {
        // Arrange
        var cut = RenderPalette(CommandItems(Overlays.PaletteCommands));

        // Act
        await cut.FindAll("[role=option]")[2].PointerMoveAsync(new PointerEventArgs { PointerType = "touch" });

        // Assert
        cut.ActiveId.Should().Be(cut.OptionId(0));
    }

    [Fact]
    public async Task Given_A_Mouse_Over_A_Disabled_Command_The_Active_Command_Stays()
    {
        // Arrange
        var cut = RenderPalette(CommandItems(Overlays.PaletteCommands, disabledIndex: 2));

        // Act
        await cut.FindAll("[role=option]")[2].PointerMoveAsync(new PointerEventArgs { PointerType = "mouse" });

        // Assert
        cut.ActiveId.Should().Be(cut.OptionId(0));
    }
}
