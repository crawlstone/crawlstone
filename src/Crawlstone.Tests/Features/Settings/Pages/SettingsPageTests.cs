using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Infrastructure.Live;
using Crawlstone.Features.Settings.Pages;
using Crawlstone.Tests.Features.Settings.Support;
using Crawlstone.Ui.Overlays.Toasts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Crawlstone.Tests.Features.Settings.Pages;

public class SettingsPageTests : ComponentTestBase
{
    private readonly StubSettingsEditor _editor = new();

    private readonly LiveFeed _feed = new(NullLogger<LiveFeed>.Instance);

    public SettingsPageTests()
    {
        AddAuthorization().SetAuthorized("Anna Gruber");
        Services.AddSingleton<ISettingsEditor>(_editor);
        Services.AddSingleton<ILiveFeed>(_feed);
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

    [Fact]
    public void Given_A_Section_Its_Values_Show_But_Never_A_Secret()
    {
        // Act
        var cut = Render<SettingsPage>();

        // Assert
        cut.Find(".settings-section h2").TextContent.Should().Be("Sample");
        cut.Find("#setting-sample-address").GetAttribute("value").Should().Be("https://one.example/");
        cut.Find("#setting-sample-apikey").GetAttribute("value").Should().BeNullOrEmpty();
        cut.Markup.Should().Contain("One is set. Leave this empty to keep it.");
    }

    [Fact]
    public void Given_A_Section_Whose_Secret_Crawlstone_Makes_It_Offers_A_Rotation_And_No_Field()
    {
        // Arrange
        _editor.State = StubSettingsEditor.StateAt(1) with { Settings = [_editor.State.Settings[1]] };
        Services.AddSingleton<ISecretRotation>(new StubRotation());

        // Act
        var cut = Render<SettingsPage>();

        // Assert
        cut.FindAll("input").Should().BeEmpty();
        cut.Find(".secret-line button").TextContent.Trim().Should().Be("Rotate secret");
    }

    [Fact]
    public void Given_A_Change_From_Elsewhere_The_New_Value_Shows()
    {
        // Arrange
        var cut = Render<SettingsPage>();
        _editor.State = StubSettingsEditor.StateAt(revision: 2, address: "https://two.example/");

        // Act
        _feed.Publish(new LiveUpdate(LiveTopics.Settings));

        // Assert
        cut.WaitForAssertion(() =>
            cut.Find("#setting-sample-address").GetAttribute("value").Should().Be("https://two.example/"));
    }
}
