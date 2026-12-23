using Crawlstone.Components.Ui.Overlays;
using Crawlstone.Components.Ui.Primitives;
using Crawlstone.Tests.Components.Ui.Overlays.Support;

namespace Crawlstone.Tests.Components.Ui.Overlays;

public class ToastServiceTests : OverlaysTestBase
{
    [Fact]
    public void Given_A_Title_It_Puts_Up_A_Toast_With_Its_Description_Tone_And_Action()
    {
        // Arrange
        using var toasts = new ToastService(Time);
        var action = new ToastAction(Overlays.ToastActionText, () => Task.CompletedTask);

        // Act
        var toast = toasts.Show(Overlays.ToastTitle.Default, Overlays.ToastDescription, Tone.Warning, action);

        // Assert
        toasts.Toasts.Should().Equal(toast);
        toast.Title.Should().Be(Overlays.ToastTitle.Default);
        toast.Description.Should().Be(Overlays.ToastDescription);
        toast.Tone.Should().Be(Tone.Warning);
        toast.Action.Should().Be(action);
    }

    [Fact]
    public void Given_A_Title_Alone_The_Toast_Is_Neutral_Without_Description_Or_Action()
    {
        // Arrange
        using var toasts = new ToastService(Time);

        // Act
        var toast = toasts.Show(Overlays.ToastTitle.Default);

        // Assert
        toast.Description.Should().BeNull();
        toast.Tone.Should().Be(Tone.Neutral);
        toast.Action.Should().BeNull();
    }

    [Fact]
    public void Given_A_Title_Of_80_Characters_It_Puts_It_Up()
    {
        // Arrange
        using var toasts = new ToastService(Time);

        // Act
        var toast = toasts.Show(Overlays.LongestToastTitle);

        // Assert
        Overlays.LongestToastTitle.Should().HaveLength(ToastService.MaxTitleLength);
        toast.Title.Should().Be(Overlays.LongestToastTitle);
    }

    [Fact]
    public void Given_A_Title_Over_80_Characters_It_Throws()
    {
        // Arrange
        using var toasts = new ToastService(Time);

        // Act & Assert
        FluentActions
            .Invoking(() => toasts.Show(Overlays.ToastTitle.Invalid))
            .Should()
            .Throw<ArgumentException>()
            .WithMessage("*at most 80 characters*");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_A_Blank_Title_It_Throws(string title)
    {
        // Arrange
        using var toasts = new ToastService(Time);

        // Act & Assert
        FluentActions
            .Invoking(() => toasts.Show(title))
            .Should()
            .Throw<ArgumentException>();
    }

    [Fact]
    public void Given_The_Same_Title_Twice_It_Puts_Up_Two_Toasts()
    {
        // Arrange
        using var toasts = new ToastService(Time);

        // Act
        toasts.Show(Overlays.ToastTitle.Default);
        toasts.Show(Overlays.ToastTitle.Default);

        // Assert
        toasts.Toasts.Should().HaveCount(2);
    }

    [Fact]
    public void Given_A_Toast_It_Raises_Changed()
    {
        // Arrange
        using var toasts = new ToastService(Time);
        var changes = 0;
        toasts.Changed += () => changes++;

        // Act
        toasts.Show(Overlays.ToastTitle.Default);

        // Assert
        changes.Should().Be(1);
    }

    [Fact]
    public void Given_Its_Time_Is_Up_The_Toast_Leaves_And_Changed_Is_Raised()
    {
        // Arrange
        using var toasts = new ToastService(Time);
        toasts.Show(Overlays.ToastTitle.Default);

        var changes = 0;
        toasts.Changed += () => changes++;

        // Act
        Time.Advance(Overlays.ToastLifetime);

        // Assert
        toasts.Toasts.Should().BeEmpty();
        changes.Should().Be(1);
    }

    [Fact]
    public void Given_A_Pause_The_Time_Stands_Still()
    {
        // Arrange
        using var toasts = new ToastService(Time);
        toasts.Show(Overlays.ToastTitle.Default);

        // Act
        toasts.Pause();
        Time.Advance(Overlays.ToastLifetime * 2);

        // Assert
        toasts.Toasts.Should().ContainSingle();
    }

    [Fact]
    public void Given_A_Resume_The_Toast_Stays_For_The_Time_It_Had_Left()
    {
        // Arrange
        using var toasts = new ToastService(Time);
        toasts.Show(Overlays.ToastTitle.Default);
        Time.Advance(Overlays.ToastLifetime / 2);
        toasts.Pause();
        Time.Advance(Overlays.ToastLifetime);

        // Act
        toasts.Resume();
        Time.Advance(Overlays.ToastLifetime / 2 - TimeSpan.FromMilliseconds(1));
        var beforeItsTime = toasts.Toasts.Count;

        Time.Advance(TimeSpan.FromMilliseconds(1));

        // Assert
        beforeItsTime.Should().Be(1);
        toasts.Toasts.Should().BeEmpty();
    }

    [Fact]
    public void Given_A_Toast_Put_Up_While_Paused_Its_Time_Starts_With_The_Resume()
    {
        // Arrange
        using var toasts = new ToastService(Time);
        toasts.Pause();
        toasts.Show(Overlays.ToastTitle.Default);
        Time.Advance(Overlays.ToastLifetime);

        // Act
        toasts.Resume();
        Time.Advance(Overlays.ToastLifetime - TimeSpan.FromMilliseconds(1));

        // Assert
        toasts.Toasts.Should().ContainSingle();
    }

    [Fact]
    public void Given_A_Dismiss_The_Toast_Leaves_At_Once()
    {
        // Arrange
        using var toasts = new ToastService(Time);
        var kept = toasts.Show(Overlays.ToastTitle.Default);
        var dismissed = toasts.Show(Overlays.ToastDescription);

        // Act
        toasts.Dismiss(dismissed);

        // Assert
        toasts.Toasts.Should().Equal(kept);
    }

    [Fact]
    public void Given_A_Toast_Dismissed_Twice_Changed_Is_Raised_Once()
    {
        // Arrange
        using var toasts = new ToastService(Time);
        var toast = toasts.Show(Overlays.ToastTitle.Default);

        var changes = 0;
        toasts.Changed += () => changes++;

        // Act
        toasts.Dismiss(toast);
        toasts.Dismiss(toast);

        // Assert
        changes.Should().Be(1);
    }

    [Fact]
    public void Given_A_Dismissed_Toast_Its_Time_Running_Out_Changes_Nothing()
    {
        // Arrange
        using var toasts = new ToastService(Time);
        var toast = toasts.Show(Overlays.ToastTitle.Default);
        toasts.Dismiss(toast);

        var changes = 0;
        toasts.Changed += () => changes++;

        // Act
        Time.Advance(Overlays.ToastLifetime);

        // Assert
        changes.Should().Be(0);
    }

    [Fact]
    public void Given_A_Persistent_Toast_It_Stays_Past_Its_Time()
    {
        // Arrange
        using var toasts = new ToastService(Time);
        var toast = toasts.ShowPersistent(Overlays.ToastTitle.Default);

        // Act
        Time.Advance(Overlays.ToastLifetime * 10);

        // Assert
        toasts.Toasts.Should().Equal(toast);
    }

    [Fact]
    public void Given_A_Persistent_Toast_Through_A_Pause_It_Stays_Past_Its_Time()
    {
        // Arrange
        using var toasts = new ToastService(Time);
        var toast = toasts.ShowPersistent(Overlays.ToastTitle.Default);
        toasts.Pause();
        toasts.Resume();

        // Act
        Time.Advance(Overlays.ToastLifetime * 10);

        // Assert
        toasts.Toasts.Should().Equal(toast);
    }

    [Fact]
    public void Given_A_Persistent_Toast_Dismissed_It_Leaves()
    {
        // Arrange
        using var toasts = new ToastService(Time);
        var toast = toasts.ShowPersistent(Overlays.ToastTitle.Default);

        // Act
        toasts.Dismiss(toast);

        // Assert
        toasts.Toasts.Should().BeEmpty();
    }
}
