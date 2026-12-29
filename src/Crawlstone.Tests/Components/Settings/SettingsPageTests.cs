using Crawlstone.Components.Settings;
using Crawlstone.Engine.Infrastructure.LiveData;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Settings;
using Crawlstone.Engine.Settings.Results;
using Crawlstone.Tests.Components.Settings.Support;
using Crawlstone.Ui.Overlays.Toasts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Crawlstone.Tests.Components.Settings;

public class SettingsPageTests : ComponentTestBase
{
    private readonly StubSettingsEditor _editor = new();

    private readonly LiveFeed _feed = new(NullLogger<LiveFeed>.Instance);

    private static readonly EditableSection Jobs = new("Jobs", "Jobs", []);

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
    public void Given_No_Name_In_The_Address_The_First_Place_Is_Shown_And_Marked()
    {
        // Arrange
        _editor.Others = [Jobs];

        // Act
        var cut = Render<SettingsPage>();

        // Assert
        ShownTitles(cut).Should().Equal("Jobs");
        cut.Find("[aria-current=page]").GetAttribute("href").Should().Be("/settings/jobs");
    }

    [Fact]
    public void Given_A_Place_In_The_Address_It_Alone_Is_Shown()
    {
        // Arrange
        _editor.Others = [Jobs];

        // Act
        var cut = RenderAt("sample");

        // Assert
        ShownTitles(cut).Should().Equal("Sample");
        cut.Find("[aria-current=page]").TextContent.Trim().Should().Be("Sample");
    }

    [Fact]
    public void Given_An_Address_Of_No_Place_It_Says_So()
    {
        // Act
        var cut = RenderAt("nonsense");

        // Assert
        ShownTitles(cut).Should().BeEmpty();
        cut.Find(".empty-state a").GetAttribute("href").Should().Be("/settings");
    }

    [Fact]
    public void Given_Something_Typed_A_Look_At_Another_Place_Keeps_It_And_The_List_Says_So()
    {
        // Arrange
        _editor.Others = [Jobs];
        var cut = RenderAt("sample");
        cut.Find("#setting-sample-address").Input("https://mine.example/");

        // Act
        cut.Render(parameters => parameters.Add(page => page.Slug, "jobs"));
        var mark = cut.Find(".settings-mark");

        // Assert
        ShownTitles(cut).Should().Equal("Jobs");
        mark.TextContent.Should().Be("Not saved");
        mark.ParentElement!.GetAttribute("href").Should().Be("/settings/sample");
        cut.Find("#setting-sample-address").GetAttribute("value").Should().Be("https://mine.example/");
    }

    [Fact]
    public async Task Given_What_Was_Typed_Is_Saved_The_Mark_Goes()
    {
        // Arrange
        _editor.Results.Enqueue(new SaveResult(SettingOutcome.Saved, 2, []));
        var cut = Render<SettingsPage>();
        cut.Find("#setting-sample-address").Input("https://mine.example/");
        var before = cut.FindAll(".settings-mark").Count;

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        before.Should().Be(1);
        cut.FindAll(".settings-mark").Should().BeEmpty();
    }

    [Fact]
    public void Given_Stored_Values_That_Do_Not_Count_The_List_Says_So()
    {
        // Arrange
        _editor.State = _editor.State with { Problem = SettingProblem.MustBeEnteredAgain };

        // Act
        var cut = Render<SettingsPage>();

        // Assert
        cut.Find(".settings-mark").TextContent.Should().Be("Check");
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

    [Fact]
    public void Given_A_Change_That_Could_Not_Be_Read_At_First_The_New_Value_Still_Shows()
    {
        // Arrange
        var cut = Render<SettingsPage>();
        _editor.State = StubSettingsEditor.StateAt(revision: 2, address: "https://two.example/");
        _editor.NextFailures.Enqueue(new TimeoutException());

        // Act
        _feed.Publish(new LiveUpdate(LiveTopics.Settings));

        // Assert
        cut.WaitForAssertion(() =>
            cut.Find("#setting-sample-address").GetAttribute("value").Should().Be("https://two.example/"));
        _editor.NextFailures.Should().BeEmpty();
    }

    [Fact]
    public void The_Heading_Is_There_For_Screen_Readers_Alone()
    {
        // Act
        var cut = RenderAt("sample");

        // Assert
        cut.Find("header.sr-only h1").TextContent.Should().Be("Settings");
    }

    private IRenderedComponent<SettingsPage> RenderAt(string slug) =>
        Render<SettingsPage>(parameters => parameters.Add(page => page.Slug, slug));

    private static IEnumerable<string> ShownTitles(IRenderedComponent<SettingsPage> cut) =>
        cut
            .FindAll(".settings-place:not([hidden]) .settings-section h2")
            .Select(title => title.TextContent);
}
