using Crawlstone.Ui.Foundations.Buttons;
using Crawlstone.Ui.Foundations.Icons;
using Crawlstone.Ui.Tests.Foundations.Support;
using Microsoft.AspNetCore.Components.Web;

namespace Crawlstone.Ui.Tests.Foundations.Buttons;

public class IconButtonTests : FoundationsTestBase
{
    [Fact]
    public void Renders_A_Square_Ghost_Button_Named_By_Its_Label()
    {
        // Act
        var cut = Render<IconButton>(parameters => parameters
            .Add(button => button.Icon, IconName.Settings)
            .Add(button => button.Label, Foundations.ActionLabel));

        // Assert
        cut.Find("button").GetAttribute("aria-label").Should().Be(Foundations.ActionLabel);
        cut.Find("button").GetAttribute("data-icon-only").Should().Be("true");
        cut.Find("button").GetAttribute("data-variant").Should().Be("ghost");
        cut.Find("button").HasAttribute("aria-pressed").Should().BeFalse();

        cut.Find("button svg").GetAttribute("data-icon").Should().Be("settings");
    }

    [Fact]
    public void Given_A_Variant_And_A_Size_They_Reach_The_Button()
    {
        // Act
        var cut = Render<IconButton>(parameters => parameters
            .Add(button => button.Icon, IconName.Ellipsis)
            .Add(button => button.Label, Foundations.ActionLabel)
            .Add(button => button.Variant, ButtonVariant.Outline)
            .Add(button => button.Size, ButtonSize.Small));

        // Assert
        cut.Find("button").GetAttribute("data-variant").Should().Be("outline");
        cut.Find("button").GetAttribute("data-size").Should().Be("small");
    }

    [Fact]
    public void Given_Loading_It_Shows_The_Spinner_Instead_Of_The_Icon()
    {
        // Act
        var cut = Render<IconButton>(parameters => parameters
            .Add(button => button.Icon, IconName.Settings)
            .Add(button => button.Label, Foundations.ActionLabel)
            .Add(button => button.Loading, true));

        // Assert
        cut.Find("button").GetAttribute("aria-busy").Should().Be("true");
        cut.FindAll("button svg").Should().ContainSingle();
        cut.Find("button svg").GetAttribute("data-icon").Should().Be("loader-circle");
    }

    [Theory]
    [InlineData(true, "true")]
    [InlineData(false, "false")]
    public void Given_A_Pressed_State_It_Is_A_Toggle(bool pressed, string expected)
    {
        // Act
        var cut = Render<IconButton>(parameters => parameters
            .Add(button => button.Icon, IconName.PanelLeft)
            .Add(button => button.Label, Foundations.ActionLabel)
            .Add(button => button.Pressed, pressed));

        // Assert
        cut.Find("button").GetAttribute("aria-pressed").Should().Be(expected);
    }

    [Fact]
    public void Given_Pressed_It_Is_The_Button_The_On_Style_Selects()
    {
        // Act
        var cut = Render<IconButton>(parameters => parameters
            .Add(button => button.Icon, IconName.PanelLeft)
            .Add(button => button.Label, Foundations.ActionLabel)
            .Add(button => button.Pressed, true));

        // Assert
        cut.FindAll(".button[aria-pressed=true]").Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Click_It_Raises_OnClick()
    {
        // Arrange
        var clicks = 0;

        var cut = Render<IconButton>(parameters => parameters
            .Add(button => button.Icon, IconName.X)
            .Add(button => button.Label, Foundations.ActionLabel)
            .Add(button => button.OnClick, () => clicks++));

        // Act
        await cut.Find("button").ClickAsync(new MouseEventArgs());

        // Assert
        clicks.Should().Be(1);
    }

    [Fact]
    public async Task Given_Disabled_It_Is_Disabled_And_Ignores_Clicks()
    {
        // Arrange
        var clicks = 0;

        var cut = Render<IconButton>(parameters => parameters
            .Add(button => button.Icon, IconName.X)
            .Add(button => button.Label, Foundations.ActionLabel)
            .Add(button => button.Disabled, true)
            .Add(button => button.OnClick, () => clicks++));

        // Act
        await cut.Find("button").ClickAsync(new MouseEventArgs());

        // Assert
        cut.Find("button").HasAttribute("disabled").Should().BeTrue();
        clicks.Should().Be(0);
    }

    [Fact]
    public void Given_A_Repeating_Icon_Button_It_Tells_The_Page_Script()
    {
        // Act
        var cut = Render<IconButton>(parameters => parameters
            .Add(button => button.Icon, IconName.Copy)
            .Add(button => button.Label, Foundations.ActionLabel)
            .Add(button => button.Repeats, true));

        // Assert
        cut.Find("button").GetAttribute("data-repeats").Should().Be("true");
    }
}
