using Crawlstone.Components.Ui.Foundations;
using Crawlstone.Components.Ui.Overlays;
using Crawlstone.Tests.Components.Ui.Overlays.Support;
using Microsoft.AspNetCore.Components.Web;

namespace Crawlstone.Tests.Components.Ui.Overlays;

public class TooltipTests : OverlaysTestBase
{
    [Fact]
    public void Renders_The_Hint_As_A_Tooltip_That_Describes_The_Trigger()
    {
        // Act
        var cut = Render<Tooltip>(parameters => parameters
            .Add(tooltip => tooltip.Text, Overlays.Hint)
            .Add<Button, IReadOnlyDictionary<string, object>>(tooltip => tooltip.ChildContent, TriggerButton));

        // Assert
        cut.Find("[role=tooltip]").TextContent.Trim().Should().Be(Overlays.Hint);
        cut.Find("button").GetAttribute("aria-describedby").Should().Be(cut.Find("[role=tooltip]").Id);
        cut.Find("[role=tooltip]").GetAttribute("data-side").Should().Be("top");
        cut.Find(".tooltip").HasAttribute("data-open").Should().BeFalse();
    }

    [Theory]
    [InlineData(TooltipSide.Top, "top")]
    [InlineData(TooltipSide.Right, "right")]
    [InlineData(TooltipSide.Bottom, "bottom")]
    [InlineData(TooltipSide.Left, "left")]
    public void Given_A_Side_It_Sets_The_Side_Attribute(TooltipSide side, string expected)
    {
        // Act
        var cut = Render<Tooltip>(parameters => parameters
            .Add(tooltip => tooltip.Text, Overlays.Hint)
            .Add(tooltip => tooltip.Side, side)
            .Add<Button, IReadOnlyDictionary<string, object>>(tooltip => tooltip.ChildContent, TriggerButton));

        // Assert
        cut.Find("[role=tooltip]").GetAttribute("data-side").Should().Be(expected);
    }

    [Fact]
    public void It_Anchors_The_Hint_To_Its_Root()
    {
        // Act
        var cut = Render<Tooltip>(parameters => parameters
            .Add(tooltip => tooltip.Text, Overlays.Hint)
            .Add<Button, IReadOnlyDictionary<string, object>>(tooltip => tooltip.ChildContent, TriggerButton));

        var anchor = $"--{cut.Find("[role=tooltip]").Id}";

        // Assert
        cut.Find(".tooltip").GetAttribute("style").Should().Be($"anchor-name: {anchor}");
        cut.Find("[role=tooltip]").GetAttribute("style").Should().Be($"position-anchor: {anchor}");
    }

    [Fact]
    public void Given_Open_It_Shows_Without_Hover_Or_Focus()
    {
        // Act
        var cut = Render<Tooltip>(parameters => parameters
            .Add(tooltip => tooltip.Text, Overlays.Hint)
            .Add(tooltip => tooltip.Open, true)
            .Add<Button, IReadOnlyDictionary<string, object>>(tooltip => tooltip.ChildContent, TriggerButton));

        // Assert
        cut.Find(".tooltip").GetAttribute("data-open").Should().Be("true");
    }

    [Fact]
    public async Task Given_Escape_On_The_Trigger_It_Hides_The_Hint()
    {
        // Arrange
        var cut = Render<Tooltip>(parameters => parameters
            .Add(tooltip => tooltip.Text, Overlays.Hint)
            .Add<Button, IReadOnlyDictionary<string, object>>(tooltip => tooltip.ChildContent, TriggerButton));

        // Act
        await cut.Find("button").KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });

        // Assert
        cut.Find(".tooltip").GetAttribute("data-dismissed").Should().Be("true");
    }

    [Fact]
    public async Task Given_Another_Key_On_The_Trigger_The_Hint_Stays()
    {
        // Arrange
        var cut = Render<Tooltip>(parameters => parameters
            .Add(tooltip => tooltip.Text, Overlays.Hint)
            .Add<Button, IReadOnlyDictionary<string, object>>(tooltip => tooltip.ChildContent, TriggerButton));

        // Act
        await cut.Find("button").KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });

        // Assert
        cut.Find(".tooltip").HasAttribute("data-dismissed").Should().BeFalse();
    }

    [Fact]
    public async Task Given_Escape_The_Hint_Shows_Again_Once_The_Pointer_Left()
    {
        // Arrange
        var cut = Render<Tooltip>(parameters => parameters
            .Add(tooltip => tooltip.Text, Overlays.Hint)
            .Add<Button, IReadOnlyDictionary<string, object>>(tooltip => tooltip.ChildContent, TriggerButton));

        await cut.Find("button").KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });

        // Act
        await cut.Find(".tooltip").PointerLeaveAsync(new PointerEventArgs());

        // Assert
        cut.Find(".tooltip").HasAttribute("data-dismissed").Should().BeFalse();
    }

    [Fact]
    public async Task Given_Escape_The_Hint_Shows_Again_Once_Focus_Left()
    {
        // Arrange
        var cut = Render<Tooltip>(parameters => parameters
            .Add(tooltip => tooltip.Text, Overlays.Hint)
            .Add<Button, IReadOnlyDictionary<string, object>>(tooltip => tooltip.ChildContent, TriggerButton));

        await cut.Find("button").KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });

        // Act
        await cut.Find("button").FocusOutAsync(new FocusEventArgs());

        // Assert
        cut.Find(".tooltip").HasAttribute("data-dismissed").Should().BeFalse();
    }

    [Fact]
    public void It_Lets_Escape_Hide_A_Hint_The_Pointer_Shows_Once_For_The_Page()
    {
        // Arrange
        var cut = Render<Tooltip>(parameters => parameters
            .Add(tooltip => tooltip.Text, Overlays.Hint)
            .Add<Button, IReadOnlyDictionary<string, object>>(tooltip => tooltip.ChildContent, TriggerButton));

        // Act
        cut.Render(parameters => parameters.Add(tooltip => tooltip.Side, TooltipSide.Bottom));

        // Assert
        Overlay.VerifyInvoke("dismissTooltipsOnEscape", calledTimes: 1);
    }

    [Fact]
    public void Given_A_Class_And_Attributes_They_Land_On_The_Root()
    {
        // Act
        var cut = Render<Tooltip>(parameters => parameters
            .Add(tooltip => tooltip.Text, Overlays.Hint)
            .Add(tooltip => tooltip.Class, Overlays.CssClass)
            .AddUnmatched("data-testid", Overlays.CssClass)
            .Add<Button, IReadOnlyDictionary<string, object>>(tooltip => tooltip.ChildContent, TriggerButton));

        // Assert
        cut.Find(".tooltip").ClassList.Should().Equal("tooltip", Overlays.CssClass);
        cut.Find(".tooltip").GetAttribute("data-testid").Should().Be(Overlays.CssClass);
    }
}
