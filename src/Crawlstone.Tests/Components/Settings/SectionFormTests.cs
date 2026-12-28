using AngleSharp.Dom;
using Crawlstone.Components.Settings;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Settings;
using Crawlstone.Engine.Settings.Results;
using Crawlstone.Tests.Components.Settings.Support;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Components.Settings;

public class SectionFormTests : ComponentTestBase
{
    private const string Address = "#setting-sample-address";

    private const string ApiKey = "#setting-sample-apikey";

    private readonly StubSettingsEditor _editor = new();

    public SectionFormTests()
    {
        Services.AddSingleton<ISettingsEditor>(_editor);
        Services.AddSingleton(TimeProvider.System);
    }

    [Fact]
    public async Task Given_Two_Changed_Fields_One_Save_Sends_Both_With_The_Revision()
    {
        // Arrange
        Answer(SettingOutcome.Saved);
        var cut = RenderForm();
        cut.Find(Address).Input("https://two.example/");
        cut.Find(ApiKey).Input("fake-key");

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        _editor.Saves.Should().ContainSingle();
        _editor.Saves[0].Revision.Should().Be(1);
        _editor.Saves[0].Values.Should().BeEquivalentTo(new Dictionary<string, string?>
        {
            ["Address"] = "https://two.example/",
            ["ApiKey"] = "fake-key"
        });
        cut.Find(".section-actions [role=status]").TextContent.Should().Be("Saved");
    }

    [Fact]
    public async Task Given_An_Untouched_Secret_It_Is_Not_Sent()
    {
        // Arrange
        Answer(SettingOutcome.Saved);
        var cut = RenderForm();
        cut.Find(ApiKey).Input("f");
        cut.Find(ApiKey).Input("");
        cut.Find(Address).Input("https://two.example/");

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        _editor.Saves[0].Values.Keys.Should().Equal("Address");
    }

    [Fact]
    public async Task Given_A_Refused_Value_Its_Field_Says_Why_And_Keeps_The_Input()
    {
        // Arrange
        Answer(SettingOutcome.Refused, new SettingFailure("Address", "Address must be a URL."));
        var cut = RenderForm();
        cut.Find(Address).Input("nonsense");

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        cut.Find(".form-field-error").TextContent.Trim().Should().Be("Address must be a URL.");
        cut.Find(Address).GetAttribute("value").Should().Be("nonsense");
    }

    [Fact]
    public async Task Given_A_Refused_Value_Typing_Again_Clears_Its_Error()
    {
        // Arrange
        Answer(SettingOutcome.Refused, new SettingFailure("Address", "Address must be a URL."));
        var cut = RenderForm();
        cut.Find(Address).Input("nonsense");
        await cut.Find("form").SubmitAsync();

        // Act
        cut.Find(Address).Input("https://two.example/");

        // Assert
        cut.FindAll(".form-field-error").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Change_From_Elsewhere_While_Typing_Nothing_Is_Saved_Over_It()
    {
        // Arrange
        var cut = RenderForm();
        cut.Find(Address).Input("https://mine.example/");

        // Act
        cut.Render(parameters => parameters.Add(
            form => form.State, StubSettingsEditor.StateAt(revision: 2, address: "https://theirs.example/")));
        await cut.Find("form").SubmitAsync();

        // Assert
        _editor.Saves.Should().BeEmpty();
        cut.Find(".section-overtaken").TextContent.Should().Contain("Max Moser changed these settings meanwhile.");
        cut.Find(Address).GetAttribute("value").Should().Be("https://mine.example/");
    }

    [Fact]
    public async Task Given_A_Change_From_Elsewhere_Theirs_Can_Be_Loaded()
    {
        // Arrange
        var cut = RenderForm();
        cut.Find(Address).Input("https://mine.example/");
        cut.Render(parameters => parameters.Add(
            form => form.State, StubSettingsEditor.StateAt(revision: 2, address: "https://theirs.example/")));

        // Act
        await ClickAsync(cut, "Load theirs");

        // Assert
        cut.Find(Address).GetAttribute("value").Should().Be("https://theirs.example/");
        cut.FindAll(".section-overtaken").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Confirmed_Reset_Every_Setting_Goes_Back()
    {
        // Arrange
        Answer(SettingOutcome.Saved);
        var cut = RenderForm();
        await ClickAsync(cut, "Use the configuration");
        var before = _editor.Saves.Count;

        // Act
        await cut.Find(".section-confirm").ClickAsync(new MouseEventArgs { Detail = 1 });

        // Assert
        before.Should().Be(0);
        _editor.Saves[0].Values.Should().BeEquivalentTo(new Dictionary<string, string?>
        {
            ["Address"] = null,
            ["ApiKey"] = null
        });
    }

    [Fact]
    public async Task Given_An_Open_Question_A_Section_That_Is_Hidden_Closes_It()
    {
        // Arrange
        var cut = RenderForm();
        await ClickAsync(cut, "Use the configuration");

        // Act
        cut.Render(parameters => parameters.Add(form => form.IsShown, false));
        await cut.WaitForStateAsync(() => cut.FindAll(".section-confirm").Count == 0, Timeouts.Render);
        cut.Render(parameters => parameters.Add(form => form.IsShown, true));

        // Assert
        cut.FindAll(".section-confirm").Should().BeEmpty();
        _editor.Saves.Should().BeEmpty();
    }

    [Fact]
    public void A_Field_Takes_No_More_Than_One_Message_Holds()
    {
        // Act
        var cut = RenderForm();

        // Assert
        cut.FindAll("input").Should().AllSatisfy(input => input.GetAttribute("maxlength").Should().Be("4096"));
    }

    [Fact]
    public async Task Given_A_Save_That_Fails_It_Says_So_And_Keeps_The_Input()
    {
        // Arrange
        var cut = RenderForm();
        cut.Find(Address).Input("https://two.example/");

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        cut.Find(".section-failure").TextContent.Trim().Should().Be("Couldn't save. Try again.");
        cut.Find(Address).GetAttribute("value").Should().Be("https://two.example/");
    }

    [Fact]
    public void Given_Stored_Values_That_Are_Switched_Off_It_Names_The_Switch()
    {
        // Arrange
        var state = StubSettingsEditor.StateAt(1) with
        {
            Section = StubSettingsEditor.Section with { IgnoredBy = "SAMPLE_IGNORE_STORED" }
        };

        // Act
        var cut = RenderForm(state);

        // Assert
        cut.Find(".section-problem").TextContent.Should().Contain("SAMPLE_IGNORE_STORED is on");
    }

    private void Answer(SettingOutcome outcome, params SettingFailure[] failures) =>
        _editor.Results.Enqueue(new SaveResult(outcome, 2, failures));

    private IRenderedComponent<SectionForm> RenderForm(SectionState? state = null) =>
        Render<SectionForm>(parameters => parameters
            .Add(form => form.State, state ?? _editor.State)
            .Add(form => form.By, new Caller(CallerKind.User, null, "Anna Gruber")));

    private static Task ClickAsync(IRenderedComponent<SectionForm> cut, string text) =>
        cut
            .FindAll("button")
            .First(button => button.TextContent.Trim() == text)
            .ClickAsync(new MouseEventArgs { Detail = 1 });
}
