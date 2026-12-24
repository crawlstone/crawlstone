using AngleSharp.Dom;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Searching;
using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Features.Settings.Pages;
using Crawlstone.Tests.Features.Settings.Support;
using Crawlstone.Ui.Overlays.Toasts;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Tests.Features.Settings.Pages;

// Two people at one secret: whoever acts does so on what their browser has shown them, or is told first
public class SecretConflictTests : ComponentTestBase
{
    private const int Old = 1;

    private const int Newer = 2;

    private static readonly SettingDefinition Secret = new(
        "Brave:ApiKey", [], typeof(BraveOptions).GetProperty(nameof(BraveOptions.ApiKey))!);

    private static readonly SettingDefinition Robots = new(
        "Fetching:RespectRobots", [], typeof(FetchingOptions).GetProperty(nameof(FetchingOptions.RespectRobots))!);

    private readonly FakeTimeProvider _time = new();

    private readonly StubSettingsEditor _editor = new() { Rotates = true };

    public SecretConflictTests()
    {
        Services.AddSingleton<ISettingsEditor>(_editor);
        Services.AddSingleton<TimeProvider>(_time);
        Services.AddSingleton<ToastService>();
    }

    [Fact]
    public async Task Given_A_Rotation_By_Somebody_Else_Under_The_Question_The_Confirmation_Is_A_Conflict()
    {
        // Arrange
        var cut = RenderRow();
        await ClickAsync(cut, "Rotate secret");
        Change(cut, Newer);

        // Act
        var confirming = ConfirmAsync(cut);
        _editor.Rotations[0].SetResult(null);
        await confirming;

        // Assert
        _editor.Versions.Should().Equal(Old);
        cut.Find(".setting-elsewhere").TextContent.Should().Contain("Ben Moser changed this just now.");
        cut.FindAll(".new-secret").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Rotation_By_Somebody_Else_Under_The_Question_A_Reset_Is_A_Conflict()
    {
        // Arrange
        _editor.Results.Enqueue(ResultOf(SettingOutcome.Conflict, Newer));
        var cut = RenderRow();
        await ClickAsync(cut, "Reset to default");
        Change(cut, Newer);

        // Act
        await ConfirmAsync(cut);

        // Assert
        _editor.Versions.Should().Equal(Old);
        cut.Find(".setting-elsewhere").TextContent.Should().Contain("Ben Moser changed this just now.");
    }

    [Fact]
    public async Task Given_A_Question_Asked_After_The_Change_Was_Shown_The_Confirmation_Counts()
    {
        // Arrange
        var cut = RenderRow();
        Change(cut, Newer);
        await ReadAsync(cut);
        await ClickAsync(cut, "Rotate secret");

        // Act
        var confirming = ConfirmAsync(cut);
        _editor.Rotations[0].SetResult("fake-new-secret");
        await confirming;

        // Assert
        _editor.Versions.Should().Equal(Newer);
    }

    [Theory]
    [InlineData("Rotate secret")]
    [InlineData("Reset to default")]
    public async Task Given_A_Question_It_Says_Who_Changed_The_Secret_Last(string button)
    {
        // Arrange
        var cut = RenderRow();
        Change(cut, Newer);

        // Act
        await ClickAsync(cut, button);

        // Assert
        cut.Find("dialog .setting-last").TextContent.Should().Contain("by Ben Moser");
    }

    [Fact]
    public async Task Given_A_Change_The_Browser_Has_Not_Shown_A_Question_Is_About_The_Old_One()
    {
        // Arrange
        JSInterop.SetupVoid("Date.now");
        var cut = RenderRow();
        Change(cut, Newer);
        _editor.Results.Enqueue(ResultOf(SettingOutcome.Conflict, Newer));

        // Act
        await ClickAsync(cut, "Reset to default");
        await ConfirmAsync(cut);

        // Assert
        _editor.Versions.Should().Equal(Old);
    }

    [Fact]
    public async Task Given_A_Change_The_Browser_Has_Not_Shown_A_Save_Does_Not_Go_Over_It()
    {
        // Arrange
        JSInterop.SetupVoid("Date.now");
        _editor.Results.Enqueue(ResultOf(SettingOutcome.Conflict, Newer));
        var cut = await RenderReplacingAsync();
        Change(cut, Newer);

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        _editor.Versions.Should().Equal(Old);
        Button(cut, "Save over it").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Conflict_The_Browser_Has_Shown_A_Second_Save_Goes_Over_It()
    {
        // Arrange
        _editor.Results.Enqueue(ResultOf(SettingOutcome.Conflict, Newer));
        _editor.Results.Enqueue(ResultOf(SettingOutcome.Saved, Newer + 1));
        var cut = await RenderReplacingAsync(changed => Change(changed, Newer));
        await cut.Find("form").SubmitAsync();
        await ReadAsync(cut);

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        _editor.Versions.Should().Equal(Old, Newer);
    }

    [Theory]
    [InlineData(SettingOutcome.Refused)]
    [InlineData(null)]
    public async Task Given_A_Save_Over_It_That_Comes_To_Nothing_The_Conflict_Stays(SettingOutcome? outcome)
    {
        // Arrange
        if (outcome is { } refused) _editor.Results.Enqueue(ResultOf(refused, Newer, "Too short."));
        var cut = await RenderReplacingAsync();
        Change(cut, Newer);

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        cut.Find(".form-field-error").TextContent.Trim().Should().NotBeEmpty();
        cut.Find(".setting-elsewhere").TextContent.Should().Contain("Ben Moser changed this just now.");
        Button(cut, "Save over it").Should().NotBeNull();
    }

    [Fact]
    public async Task Given_A_New_Secret_On_Screen_That_Somebody_Replaced_It_Says_So_And_Lets_Go()
    {
        // Arrange
        var cut = await RotateAsync();
        Change(cut, Newer);
        var before = cut.FindAll(".setting-replaced").Count;

        // Act
        Change(cut, Newer + 1);

        // Assert
        before.Should().Be(0);
        cut.Find(".setting-replaced[role=alert]").TextContent.Should().Contain("Ben Moser changed the secret again");
        Button(cut, "Close").HasAttribute("disabled").Should().BeFalse();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_A_Secret_On_Screen_Escape_Closes_Only_One_That_Was_Replaced(bool isReplaced)
    {
        // Arrange
        var cut = await RotateAsync();
        Change(cut, isReplaced ? Newer + 1 : Newer);
        await ReadAsync(cut);

        // Act
        await cut.Find("dialog:has(.new-secret)").TriggerEventAsync("onclose", EventArgs.Empty);

        // Assert
        cut.FindAll(".new-secret").Should().HaveCount(isReplaced ? 0 : 1);
    }

    [Fact]
    public async Task Given_A_Dead_Secret_The_Browser_Has_Not_Told_Of_It_Stays_On_Screen()
    {
        // Arrange
        var cut = await RotateAsync();
        await ClickAsync(cut, "Copy");
        JSInterop.SetupVoid("Date.now");
        Change(cut, Newer + 1);

        // Act
        await ClickAsync(cut, "Close");

        // Assert
        cut.FindAll(".new-secret").Should().ContainSingle();
        Button(cut, "Close").GetAttribute("aria-busy").Should().Be("true");
    }

    [Fact]
    public async Task Given_A_Rotation_That_Failed_On_Its_Way_It_Says_That_It_May_Have_Happened()
    {
        // Arrange
        var reloads = 0;
        var cut = RenderRow(_ => reloads++);
        await ClickAsync(cut, "Rotate secret");
        var confirming = ConfirmAsync(cut);

        // Act
        _editor.Rotations[0].SetException(new TimeoutException());
        await confirming;

        // Assert
        reloads.Should().Be(1);
        cut.Find(".form-field-error").TextContent.Should().Contain("can't tell whether the secret was rotated");
    }

    [Fact]
    public async Task Given_News_While_The_Browser_Is_Asked_Its_Answer_Is_About_What_Was_There_Before()
    {
        // Arrange
        var asked = 0;
        JSInterop.SetupVoid("Date.now", _ => asked > 0);
        var first = JSInterop.SetupVoid("Date.now", _ => asked == 0);
        var cut = RenderRow();
        Change(cut, Newer);
        asked++;
        Change(cut, Newer + 1);
        _editor.Results.Enqueue(ResultOf(SettingOutcome.Conflict, Newer + 1));

        // Act
        first.SetVoidResult();
        await ReadAsync(cut);
        await ClickAsync(cut, "Reset to default");
        await ConfirmAsync(cut);

        // Assert
        _editor.Versions.Should().Equal(Newer);
    }

    [Fact]
    public async Task Given_An_Own_Change_The_Next_One_Needs_No_Answer_Of_The_Browser()
    {
        // Arrange
        JSInterop.SetupVoid("Date.now");
        _editor.Results.Enqueue(ResultOf(SettingOutcome.Saved, Newer));
        _editor.Results.Enqueue(ResultOf(SettingOutcome.Saved, Newer + 1));
        var cut = RenderRow(changed => Change(changed, Newer, Robots), Robots);
        await cut.Find("[role=switch]").ClickAsync();

        // Act
        await cut.Find("[role=switch]").ClickAsync();

        // Assert
        _editor.Versions.Should().Equal(Old, Newer);
    }

    [Fact]
    public async Task Given_A_Change_The_Browser_Has_Not_Shown_A_Switch_Does_Not_Go_Over_It()
    {
        // Arrange
        JSInterop.SetupVoid("Date.now");
        _editor.Results.Enqueue(ResultOf(SettingOutcome.Conflict, Newer));
        var cut = RenderRow(definition: Robots);
        Change(cut, Newer, Robots);

        // Act
        await cut.Find("[role=switch]").ClickAsync();

        // Assert
        _editor.Versions.Should().Equal(Old);
    }

    [Fact]
    public async Task Given_A_Browser_That_Is_Gone_Nothing_Is_Rotated()
    {
        // Arrange
        JSInterop.SetupVoid("Date.now").SetException(new TaskCanceledException());
        var cut = RenderRow();
        await ClickAsync(cut, "Rotate secret");

        // Act
        await ConfirmAsync(cut);

        // Assert
        _editor.Rotations.Should().BeEmpty();
        cut.Find(".form-field-error").TextContent.Should().Contain("nothing was rotated");
    }

    [Fact]
    public async Task Given_A_Warning_That_Came_Under_The_Finger_A_Save_Is_A_Conflict()
    {
        // Arrange
        _editor.Results.Enqueue(ResultOf(SettingOutcome.Conflict, Newer));
        var cut = await RenderReplacingAsync();
        Change(cut, Newer);

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        _editor.Versions.Should().Equal(Old);
        cut.Find(".setting-elsewhere").TextContent.Should().Contain("Ben Moser changed this just now.");
    }

    [Fact]
    public async Task Given_A_Switch_That_Turned_Under_The_Finger_A_Click_Is_A_Conflict()
    {
        // Arrange
        _editor.Results.Enqueue(ResultOf(SettingOutcome.Conflict, Newer));
        var cut = RenderRow(definition: Robots);
        Change(cut, Newer, Robots);

        // Act
        await cut.Find("[role=switch]").ClickAsync();

        // Assert
        _editor.Versions.Should().Equal(Old);
    }

    [Fact]
    public async Task Given_A_Warning_Its_Save_Is_Ready_Once_It_Can_Have_Been_Read()
    {
        // Arrange
        _editor.Results.Enqueue(ResultOf(SettingOutcome.Saved, Newer + 1));
        var cut = await RenderReplacingAsync();
        Change(cut, Newer);
        var before = Button(cut, "Save over it").GetAttribute("aria-busy");

        // Act
        await ReadAsync(cut);
        var after = Button(cut, "Save over it").GetAttribute("aria-busy");
        await cut.Find("form").SubmitAsync();

        // Assert
        before.Should().Be("true");
        after.Should().BeNull();
        _editor.Versions.Should().Equal(Newer);
    }

    [Fact]
    public async Task Given_Newer_News_While_The_First_Is_Read_It_Takes_Its_Own_Time()
    {
        // Arrange
        _editor.Results.Enqueue(ResultOf(SettingOutcome.Conflict, Newer + 1));
        var cut = await RenderReplacingAsync();
        Change(cut, Newer);
        Change(cut, Newer + 1);

        // Act
        await ReadAsync(cut);
        await cut.Find("form").SubmitAsync();

        // Assert
        _editor.Versions.Should().Equal(Newer);
    }

    [Fact]
    public async Task Given_Typing_That_Starts_As_The_News_Comes_It_Warns()
    {
        // Arrange
        var cut = RenderRow();
        Change(cut, Newer);

        // Act
        await ClickAsync(cut, "Replace");

        // Assert
        cut.Find(".setting-elsewhere").TextContent.Should().Contain("Ben Moser changed this just now.");
    }

    [Fact]
    public async Task Given_An_Own_Change_That_Somebody_Replaced_The_Row_No_Longer_Says_Saved()
    {
        // Arrange
        _editor.Results.Enqueue(ResultOf(SettingOutcome.Saved, Newer));
        var cut = await RenderReplacingAsync(changed => Change(changed, Newer));
        await cut.Find("form").SubmitAsync();
        var before = cut.Find("[role=status]").TextContent;

        // Act
        Change(cut, Newer + 1);

        // Assert
        before.Should().Be("Saved");
        cut.Find("[role=status]").TextContent.Should().Be("Ben Moser changed it after you");
        cut.Find(".setting-meta").TextContent.Should().NotContain("Changed");
    }

    [Theory]
    [InlineData(true, "The old secret stops at once.")]
    [InlineData(false, "There is no secret yet.")]
    public async Task Given_The_Question_To_Rotate_It_Speaks_Of_An_Old_Secret_Only_If_There_Is_One(
        bool isSet, string words)
    {
        // Arrange
        var cut = RenderRow();
        cut.Render(parameters => parameters.Add(row => row.State, StateOf(Old) with { IsSet = isSet }));

        // Act
        await ClickAsync(cut, "Rotate secret");

        // Assert
        cut.Find("dialog[data-state=open]").TextContent.Should().Contain(words);
    }

    [Fact]
    public async Task Given_A_Secret_That_Cannot_Be_Read_The_Question_To_Rotate_It_Says_So()
    {
        // Arrange
        var cut = RenderRow();
        var unread = StateOf(Old) with { IsSet = false, Problem = SettingProblem.MustBeEnteredAgain };
        cut.Render(parameters => parameters.Add(row => row.State, unread));

        // Act
        await ClickAsync(cut, "Rotate secret");

        // Assert
        var question = cut.Find("dialog[data-state=open]").TextContent;
        question.Should().Contain("Crawlstone can't read the stored secret.");
        question.Should().NotContain("There is no secret yet.");
    }

    [Fact]
    public async Task Given_An_Own_Rotation_That_Somebody_Replaced_The_Row_Says_So()
    {
        // Arrange
        var cut = await RotateAsync();

        // Act
        Change(cut, Newer + 1);

        // Assert
        cut.Find("[role=status]").TextContent.Should().Be("Ben Moser changed it after you");
        cut.Find(".setting-meta").TextContent.Should().NotContain("Changed");
    }

    [Fact]
    public async Task Given_A_Saved_Secret_An_Own_Rotation_Is_Not_Told_As_Somebody_Else_s()
    {
        // Arrange
        _editor.Results.Enqueue(ResultOf(SettingOutcome.Saved, Newer));
        var cut = await RenderReplacingAsync(changed => Change(changed, _editor.Rotations.Count + Newer));
        await cut.Find("form").SubmitAsync();
        await ClickAsync(cut, "Rotate secret");
        var confirming = ConfirmAsync(cut);

        // Act
        _editor.Rotations[0].SetResult("fake-new-secret");
        await confirming;

        // Assert
        cut.Find("[role=status]").TextContent.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Lost_Answer_The_Browser_Is_Asked_Again_After_A_While()
    {
        // Arrange
        _editor.Results.Enqueue(ResultOf(SettingOutcome.Saved, Newer + 1));
        JSInterop.SetupVoid("Date.now").SetException(new TaskCanceledException());
        var cut = await RenderReplacingAsync();
        Change(cut, Newer);
        var askedAtOnce = JSInterop.Invocations["Date.now"].Count;

        // Act
        JSInterop.SetupVoid("Date.now").SetVoidResult();
        await ReadAsync(cut);
        await ReadAsync(cut);
        await cut.Find("form").SubmitAsync();

        // Assert
        askedAtOnce.Should().Be(1);
        _editor.Versions.Should().Equal(Newer);
    }

    // As long as a warning needs to be read, after which a click is meant
    private Task ReadAsync(IRenderedComponent<SettingRow> cut) =>
        cut.InvokeAsync(() => _time.Advance(SettingRow.ReadingTime));

    private IRenderedComponent<SettingRow> RenderRow(
        Action<IRenderedComponent<SettingRow>>? onChanged = null, SettingDefinition? definition = null)
    {
        IRenderedComponent<SettingRow>? cut = null;

        return cut = Render<SettingRow>(parameters => parameters
            .Add(row => row.State, StateOf(Old, definition))
            .Add(row => row.By, new Caller(CallerKind.User, null, "Anna Gruber"))
            .Add(row => row.Changed, () => onChanged?.Invoke(cut!)));
    }

    private async Task<IRenderedComponent<SettingRow>> RenderReplacingAsync(
        Action<IRenderedComponent<SettingRow>>? onChanged = null)
    {
        var cut = RenderRow(onChanged);
        await ClickAsync(cut, "Replace");
        cut.Find("input").Input("fake-secret");

        return cut;
    }

    private async Task<IRenderedComponent<SettingRow>> RotateAsync()
    {
        var cut = RenderRow();
        await ClickAsync(cut, "Rotate secret");
        var confirming = ConfirmAsync(cut);
        _editor.Rotations[0].SetResult("fake-new-secret");
        await confirming;

        return cut;
    }

    // What the page does when it reads that somebody else changed the setting
    private static void Change(
        IRenderedComponent<SettingRow> cut, int version, SettingDefinition? definition = null) =>
        cut.Render(parameters => parameters.Add(row => row.State, StateOf(version, definition)));

    private static SettingState StateOf(int version, SettingDefinition? definition = null) =>
        new(definition ?? Secret, version)
        {
            IsSet = true,
            IsOverridden = true,
            HasDefault = true,
            ChangedAt = new DateTimeOffset(2026, 11, 2, 12, 0, 0, TimeSpan.Zero),
            ChangedBy = "Ben Moser"
        };

    private static SettingResult ResultOf(SettingOutcome outcome, int version, params string[] problems) =>
        new(outcome, StateOf(version), problems)
        {
            SavedVersion = outcome is SettingOutcome.Saved ? version : null
        };

    private static Task ConfirmAsync(IRenderedComponent<SettingRow> cut) =>
        cut.Find(".setting-confirm").ClickAsync(new MouseEventArgs { Detail = 1 });

    private static Task ClickAsync(IRenderedComponent<SettingRow> cut, string text) =>
        Button(cut, text).ClickAsync(new MouseEventArgs { Detail = 1 });

    private static IElement Button(IRenderedComponent<SettingRow> cut, string text) =>
        cut.FindAll("button").First(button => button.TextContent.Trim().StartsWith(text, StringComparison.Ordinal));
}
