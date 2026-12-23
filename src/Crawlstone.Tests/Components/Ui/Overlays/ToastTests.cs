using Crawlstone.Components.Ui.Overlays;
using Crawlstone.Components.Ui.Primitives;
using Crawlstone.Tests.Components.Ui.Overlays.Support;
using Microsoft.AspNetCore.Components.Web;

namespace Crawlstone.Tests.Components.Ui.Overlays;

public class ToastTests : OverlaysTestBase
{
    [Fact]
    public void Renders_Its_Title_And_A_Dismiss_Button()
    {
        // Act
        var cut = Render<Toast>(parameters => parameters.Add(toast => toast.Title, Overlays.ToastTitle.Default));

        // Assert
        cut.Find(".toast-title").TextContent.Should().Be(Overlays.ToastTitle.Default);
        cut.Find(".toast").GetAttribute("data-tone").Should().Be("neutral");
        cut.FindAll(".toast-description").Should().BeEmpty();
        cut.FindAll(".toast-action").Should().BeEmpty();

        cut.Find("button.toast-dismiss").GetAttribute("aria-label").Should().Be("Dismiss");
    }

    [Fact]
    public void Given_A_Description_It_Shows_It_Under_The_Title()
    {
        // Act
        var cut = Render<Toast>(parameters => parameters
            .Add(toast => toast.Title, Overlays.ToastTitle.Default)
            .Add(toast => toast.Description, Overlays.ToastDescription));

        // Assert
        cut.Find(".toast-title + .toast-description").TextContent.Should().Be(Overlays.ToastDescription);
    }

    [Theory]
    [InlineData(Tone.Info, "info")]
    [InlineData(Tone.Success, "circle-check")]
    [InlineData(Tone.Warning, "triangle-exclamation-point")]
    [InlineData(Tone.Danger, "circle-x")]
    public void Given_A_Tone_It_Shows_The_Tones_Icon_In_Its_Color(Tone tone, string icon)
    {
        // Act
        var cut = Render<Toast>(parameters => parameters
            .Add(toast => toast.Title, Overlays.ToastTitle.Default)
            .Add(toast => toast.Tone, tone));

        // Assert
        cut.Find(".toast").GetAttribute("data-tone").Should().Be(tone.DataValue);
        cut.Find(".toast-icon").GetAttribute("data-icon").Should().Be(icon);
        cut.Find(".toast-icon").GetAttribute("data-tone").Should().Be(tone.DataValue);
    }

    [Theory]
    [InlineData(Tone.Neutral)]
    [InlineData(Tone.Signal)]
    public void Given_A_Tone_Without_An_Icon_It_Shows_None(Tone tone)
    {
        // Act
        var cut = Render<Toast>(parameters => parameters
            .Add(toast => toast.Title, Overlays.ToastTitle.Default)
            .Add(toast => toast.Tone, tone));

        // Assert
        cut.FindAll(".toast-icon").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Click_On_Dismiss_It_Raises_OnDismiss()
    {
        // Arrange
        var dismissed = 0;
        var cut = Render<Toast>(parameters => parameters
            .Add(toast => toast.Title, Overlays.ToastTitle.Default)
            .Add(toast => toast.OnDismiss, () => dismissed++));

        // Act
        await cut.Find("button.toast-dismiss").ClickAsync(new MouseEventArgs());

        // Assert
        dismissed.Should().Be(1);
    }

    [Fact]
    public void Given_An_Action_It_Shows_A_Button_With_Its_Text()
    {
        // Act
        var cut = Render<Toast>(parameters => parameters
            .Add(toast => toast.Title, Overlays.ToastTitle.Default)
            .Add(toast => toast.Action, new ToastAction(Overlays.ToastActionText, () => Task.CompletedTask)));

        // Assert
        cut.Find("button.toast-action").TextContent.Trim().Should().Be(Overlays.ToastActionText);
    }

    [Fact]
    public async Task Given_A_Click_On_The_Action_It_Runs_It_Then_Raises_OnDismiss()
    {
        // Arrange
        var steps = new List<string>();
        var action = RecordedAction(Overlays.ToastActionText, steps);
        var cut = Render<Toast>(parameters => parameters
            .Add(toast => toast.Title, Overlays.ToastTitle.Default)
            .Add(toast => toast.Action, action)
            .Add(toast => toast.OnDismiss, () => steps.Add(nameof(Toast.OnDismiss))));

        // Act
        await cut.Find("button.toast-action").ClickAsync(new MouseEventArgs());

        // Assert
        steps.Should().Equal(Overlays.ToastActionText, nameof(Toast.OnDismiss));
    }

    [Fact]
    public void Given_A_Class_And_Attributes_They_Land_On_Its_Root()
    {
        // Act
        var cut = Render<Toast>(parameters => parameters
            .Add(toast => toast.Title, Overlays.ToastTitle.Default)
            .Add(toast => toast.Class, Overlays.CssClass)
            .AddUnmatched("data-testid", Overlays.CssClass));

        // Assert
        cut.Find(".toast").ClassList.Should().Equal("toast", Overlays.CssClass);
        cut.Find(".toast").GetAttribute("data-testid").Should().Be(Overlays.CssClass);
    }
}
