using Flint.Components.Ui.Overlays;
using Flint.Features.Settings.Pages;
using Flint.Infrastructure.Live;
using Flint.Tests.Features.Settings.Support;
using Flint.Tests.Testing.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Flint.Tests.Features.Settings.Pages;

// The states a real host can't be brought to
public class SettingsPageStateTests : ComponentTestBase
{
    private readonly StubSettingsEditor _editor = new();

    public SettingsPageStateTests()
    {
        AddAuthorization().SetAuthorized("Anna Gruber");
        Services.AddSingleton<ISettingsEditor>(_editor);
        Services.AddSingleton<ILiveFeed>(new LiveFeed(NullLogger<LiveFeed>.Instance));
        Services.AddSingleton(TimeProvider.System);
        Services.AddSingleton<ToastService>();
    }

    [Fact]
    public void Given_Settings_On_Their_Way_A_Skeleton_Shows()
    {
        // Arrange
        _editor.Holds = true;

        // Act
        var cut = Render<SettingsPage>();

        // Assert
        cut.Find("[aria-busy=true]");
    }

    [Fact]
    public void Given_No_Answer_It_Says_So_And_Tries_Again()
    {
        // Arrange
        _editor.Failure = new TimeoutException();
        var cut = Render<SettingsPage>();
        var content = cut.Find(".settings-page").ReferenceId;
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("The settings couldn't be read."));
        _editor.Failure = null;

        // Act
        cut.Find(".empty-state button").Click();

        // Assert
        cut.WaitForAssertion(() => cut.Markup.Should().NotContain("couldn't be read"));
        JSInterop.FocusedReferenceId.Should().Be(content);
    }
}
