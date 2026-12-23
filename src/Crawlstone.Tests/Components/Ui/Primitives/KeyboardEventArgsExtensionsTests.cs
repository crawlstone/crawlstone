using Microsoft.AspNetCore.Components.Web;
using Crawlstone.Components.Ui.Primitives;
using Crawlstone.Tests.Components.Ui.Primitives.Support;

namespace Crawlstone.Tests.Components.Ui.Primitives;

public class KeyboardEventArgsExtensionsTests : PrimitivesTestBase
{
    [Fact]
    public void Given_A_Key_Alone_Its_Chord_Is_The_Key_And_No_Shortcut()
    {
        // Act
        KeyboardEventArgs args = Key.Down;

        // Assert
        args.KeyChord.Should().Be("ArrowDown");
        args.IsShortcut.Should().BeFalse();
    }

    [Fact]
    public void Given_Shift_The_Chord_Leaves_It_Out_As_Part_Of_The_Key_Typed()
    {
        // Act
        KeyboardEventArgs args = Key.Down + Key.Shift;

        // Assert
        args.KeyChord.Should().Be("ArrowDown");
        args.IsShortcut.Should().BeFalse();
    }

    [Theory]
    [InlineData("Alt")]
    [InlineData("Control")]
    [InlineData("Meta")]
    public void Given_Alt_Control_Or_Meta_The_Chord_Names_It_Before_The_Key_As_A_Shortcut(string modifier)
    {
        // Act
        KeyboardEventArgs args = Key.Down.HeldWith(modifier);

        // Assert
        args.KeyChord.Should().Be($"{modifier}+ArrowDown");
        args.IsShortcut.Should().BeTrue();
    }

    [Fact]
    public void Given_Every_Modifier_The_Chord_Names_Control_Alt_And_Meta_In_That_Order()
    {
        // Act
        KeyboardEventArgs args = Key.Down + Key.Command + Key.Alt + Key.Control;

        // Assert
        args.KeyChord.Should().Be("Control+Alt+Meta+ArrowDown");
    }
}
