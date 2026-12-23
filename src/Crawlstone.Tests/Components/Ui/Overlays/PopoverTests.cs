using Microsoft.JSInterop;
using Crawlstone.Components.Ui.Foundations;
using Crawlstone.Components.Ui.Overlays;
using Crawlstone.Tests.Components.Ui.Overlays.Support;

namespace Crawlstone.Tests.Components.Ui.Overlays;

public class PopoverTests : OverlaysTestBase
{
    [Fact]
    public void Renders_The_Trigger_Connected_To_A_Closed_Popup()
    {
        // Act
        var cut = Render<Popover>(parameters => parameters
            .Add<Button, IReadOnlyDictionary<string, object>>(popover => popover.Trigger, TriggerButton)
            .AddChildContent(Overlays.Paragraph));

        // Assert
        cut.Find("button").GetAttribute("popovertarget").Should().Be(cut.Find("[popover]").Id);
        cut.Find("button").GetAttribute("aria-haspopup").Should().Be("dialog");
        cut.Find("button").GetAttribute("aria-expanded").Should().Be("false");
        cut.Find("button").GetAttribute("aria-controls").Should().Be(cut.Find("[popover]").Id);

        cut.Find("[popover]").GetAttribute("popover").Should().Be("auto");
        cut.Find("[popover]").GetAttribute("role").Should().Be("dialog");
        cut.Find("[popover]").GetAttribute("aria-labelledby").Should().Be(cut.Find("button").Id);
        cut.Find("[popover]").TextContent.Trim().Should().Be(Overlays.Paragraph);

        Overlay.VerifyNotInvoke("showPopover");
    }

    [Fact]
    public void It_Closes_Once_Focus_Moves_Out_Of_It()
    {
        // Act
        var cut = Render<Popover>(parameters => parameters
            .Add<Button, IReadOnlyDictionary<string, object>>(popover => popover.Trigger, TriggerButton)
            .AddChildContent(Overlays.Paragraph));

        // Assert
        Overlay.VerifyInvoke("closeOnFocusOut").Assert.Targets(cut.Find("[popover]").ReferenceId);
    }

    [Fact]
    public async Task Given_The_Trigger_Opened_The_Popup_It_Raises_OpenChanged_And_Expands_The_Trigger()
    {
        // Arrange
        var changes = new List<bool>();
        var cut = Render<Popover>(parameters => parameters
            .Add<Button, IReadOnlyDictionary<string, object>>(popover => popover.Trigger, TriggerButton)
            .Add(popover => popover.OpenChanged, open => changes.Add(open)));

        GivenThePopoverIs(open: true);

        // Act
        await cut.Find("[popover]").TriggerEventAsync("ontoggle", EventArgs.Empty);

        // Assert
        changes.Should().Equal(true);
        cut.Find("button").GetAttribute("aria-expanded").Should().Be("true");
        cut.Find(".popover").GetAttribute("data-state").Should().Be("open");
    }

    [Fact]
    public async Task Given_A_Click_Outside_Or_Escape_It_Raises_OpenChanged_And_Collapses_The_Trigger()
    {
        // Arrange
        var changes = new List<bool>();
        var cut = Render<Popover>(parameters => parameters
            .Add<Button, IReadOnlyDictionary<string, object>>(popover => popover.Trigger, TriggerButton)
            .Add(popover => popover.Open, true)
            .Add(popover => popover.OpenChanged, open => changes.Add(open)));

        GivenThePopoverIs(open: false);

        // Act
        await cut.Find("[popover]").TriggerEventAsync("ontoggle", EventArgs.Empty);

        // Assert
        changes.Should().Equal(false);
        cut.Find("button").GetAttribute("aria-expanded").Should().Be("false");
    }

    [Fact]
    public async Task Given_The_Trigger_Opened_The_Popup_Focus_Moves_Into_It()
    {
        // Arrange
        var cut = Render<Popover>(parameters => parameters
            .Add<Button, IReadOnlyDictionary<string, object>>(popover => popover.Trigger, TriggerButton)
            .AddChildContent(Overlays.Paragraph));

        var popup = cut.Find("[popover]").ReferenceId;
        GivenThePopoverIs(open: true);

        // Act
        await cut.Find("[popover]").TriggerEventAsync("ontoggle", EventArgs.Empty);

        // Assert
        Overlay.VerifyInvoke("focusInside").Assert.Targets(popup);
        cut.Find("[popover]").GetAttribute("tabindex").Should().Be("-1");
    }

    [Fact]
    public async Task Given_The_Popup_Closed_Focus_Stays_Where_The_Browser_Returns_It()
    {
        // Arrange
        var cut = Render<Popover>(parameters => parameters
            .Add<Button, IReadOnlyDictionary<string, object>>(popover => popover.Trigger, TriggerButton)
            .Add(popover => popover.Open, true));

        GivenThePopoverIs(open: false);

        // Act
        await cut.Find("[popover]").TriggerEventAsync("ontoggle", EventArgs.Empty);

        // Assert
        Overlay.VerifyInvoke("focusInside", calledTimes: 1);
    }

    [Fact]
    public void Given_Open_It_Shows_The_Popup_Without_Raising_OpenChanged()
    {
        // Arrange
        var changes = new List<bool>();

        // Act
        var cut = Render<Popover>(parameters => parameters
            .Add<Button, IReadOnlyDictionary<string, object>>(popover => popover.Trigger, TriggerButton)
            .Add(popover => popover.Open, true)
            .Add(popover => popover.OpenChanged, open => changes.Add(open)));

        // Assert
        Overlay.VerifyInvoke("showPopover").Assert.Targets(cut.Find("[popover]").ReferenceId);
        cut.Find("button").GetAttribute("aria-expanded").Should().Be("true");

        changes.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_The_Toggle_Its_Own_Open_Caused_It_Raises_Nothing_More()
    {
        // Arrange
        var changes = new List<bool>();
        var opened = 0;
        var cut = Render<Popover>(parameters => parameters
            .Add<Button, IReadOnlyDictionary<string, object>>(popover => popover.Trigger, TriggerButton)
            .Add(popover => popover.Open, true)
            .Add(popover => popover.OpenChanged, open => changes.Add(open))
            .Add(popover => popover.OnOpened, () => opened++));

        GivenThePopoverIs(open: true);

        // Act
        await cut.Find("[popover]").TriggerEventAsync("ontoggle", EventArgs.Empty);

        // Assert
        changes.Should().BeEmpty();
        opened.Should().Be(1);
    }

    [Fact]
    public async Task Given_The_Browser_Cannot_Say_Which_Way_It_Toggled_The_State_Stays()
    {
        // Arrange
        var changes = new List<bool>();
        var cut = Render<Popover>(parameters => parameters
            .Add<Button, IReadOnlyDictionary<string, object>>(popover => popover.Trigger, TriggerButton)
            .Add(popover => popover.OpenChanged, open => changes.Add(open)));

        Overlay.Setup<bool>("isPopoverOpen", _ => true).SetException(new JSException(Overlays.Paragraph));

        // Act
        await cut.Find("[popover]").TriggerEventAsync("ontoggle", EventArgs.Empty);

        // Assert
        changes.Should().BeEmpty();
        cut.Find("button").GetAttribute("aria-expanded").Should().Be("false");
    }

    [Fact]
    public void Given_Open_Turned_False_It_Hides_The_Popup()
    {
        // Arrange
        var cut = Render<Popover>(parameters => parameters
            .Add<Button, IReadOnlyDictionary<string, object>>(popover => popover.Trigger, TriggerButton)
            .Add(popover => popover.Open, true));

        var popup = cut.Find("[popover]").ReferenceId;

        // Act
        cut.Render(parameters => parameters.Add(popover => popover.Open, false));

        // Assert
        Overlay.VerifyInvoke("hidePopover").Assert.Targets(popup);
        cut.Find("button").GetAttribute("aria-expanded").Should().Be("false");
    }

    [Fact]
    public async Task Given_The_Trigger_Opened_The_Popup_It_Raises_OnOpened()
    {
        // Arrange
        var opened = 0;
        var cut = Render<Popover>(parameters => parameters
            .Add<Button, IReadOnlyDictionary<string, object>>(popover => popover.Trigger, TriggerButton)
            .Add(popover => popover.OnOpened, () => opened++));

        GivenThePopoverIs(open: true);

        // Act
        await cut.Find("[popover]").TriggerEventAsync("ontoggle", EventArgs.Empty);

        // Assert
        opened.Should().Be(1);
    }

    [Fact]
    public void It_Anchors_The_Popup_To_Its_Root_Below_And_Centered()
    {
        // Act
        var cut = Render<Popover>(parameters => parameters
            .Add<Button, IReadOnlyDictionary<string, object>>(popover => popover.Trigger, TriggerButton));

        var anchor = $"--{cut.Find("[popover]").Id}";

        // Assert
        cut.Find(".popover").GetAttribute("style").Should().Be($"anchor-name: {anchor}");
        cut.Find("[popover]").GetAttribute("style").Should().StartWith($"position-anchor: {anchor};");
        cut.Find("[popover]").GetAttribute("style").Should().Contain("position-area: block-end span-all;");
        cut.Find("[popover]").GetAttribute("data-side").Should().Be("bottom");
        cut.Find("[popover]").GetAttribute("data-align").Should().Be("center");
    }

    [Theory]
    [InlineData(PopoverSide.Top, PopoverAlign.Start, "block-start span-inline-end")]
    [InlineData(PopoverSide.Top, PopoverAlign.End, "block-start span-inline-start")]
    [InlineData(PopoverSide.Bottom, PopoverAlign.Start, "block-end span-inline-end")]
    [InlineData(PopoverSide.Bottom, PopoverAlign.End, "block-end span-inline-start")]
    [InlineData(PopoverSide.Right, PopoverAlign.Start, "inline-end span-block-end")]
    [InlineData(PopoverSide.Right, PopoverAlign.Center, "inline-end span-all")]
    [InlineData(PopoverSide.Left, PopoverAlign.End, "inline-start span-block-start")]
    public void Given_A_Side_And_An_Align_The_Popup_Takes_That_Area_Of_The_Anchor(
        PopoverSide side, PopoverAlign align, string area)
    {
        // Act
        var cut = Render<Popover>(parameters => parameters
            .Add<Button, IReadOnlyDictionary<string, object>>(popover => popover.Trigger, TriggerButton)
            .Add(popover => popover.Side, side)
            .Add(popover => popover.Align, align));

        // Assert
        cut.Find("[popover]").GetAttribute("style").Should().Contain($"position-area: {area};");
    }

    [Theory]
    [InlineData(PopoverSide.Top, "flip-block, flip-inline, flip-block flip-inline")]
    [InlineData(PopoverSide.Left, "flip-inline, flip-block, flip-inline flip-block")]
    public void Given_A_Side_The_Popup_Flips_Across_It_First(PopoverSide side, string fallbacks)
    {
        // Act
        var cut = Render<Popover>(parameters => parameters
            .Add<Button, IReadOnlyDictionary<string, object>>(popover => popover.Trigger, TriggerButton)
            .Add(popover => popover.Side, side));

        // Assert
        cut.Find("[popover]").GetAttribute("style").Should().EndWith($"position-try-fallbacks: {fallbacks}");
    }

    [Fact]
    public void Given_A_Class_And_Attributes_They_Land_On_The_Root()
    {
        // Act
        var cut = Render<Popover>(parameters => parameters
            .Add<Button, IReadOnlyDictionary<string, object>>(popover => popover.Trigger, TriggerButton)
            .Add(popover => popover.Class, Overlays.CssClass)
            .AddUnmatched("data-testid", Overlays.CssClass));

        // Assert
        cut.Find(".popover").ClassList.Should().Equal("popover", Overlays.CssClass);
        cut.Find(".popover").GetAttribute("data-testid").Should().Be(Overlays.CssClass);
    }
}
