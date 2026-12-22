using AngleSharp.Dom;
using Flint.Components.Ui.Overlays;
using Flint.Features.Searching;
using Flint.Features.Settings;
using Flint.Features.Settings.Pages;
using Flint.Infrastructure.Callers;
using Flint.Infrastructure.Settings;
using Flint.Tests.Features.Settings.Support;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Flint.Tests.Features.Settings.Pages;

// Two people at one secret: whoever acts does so on what their browser has shown them, or is told first
public class SecretConflictTests : ComponentTestBase
{
    private const int Old = 1;

    private const int Newer = 2;

    private static readonly SettingDefinition Secret = new(
        "Brave:ApiKey", [], typeof(BraveOptions).GetProperty(nameof(BraveOptions.ApiKey))!);

    private readonly StubSettingsEditor _editor = new() { Rotates = true };

    public SecretConflictTests()
    {
        Services.AddSingleton<ISettingsEditor>(_editor);
        Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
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

        // Act
        await cut.Find("dialog:has(.new-secret)").TriggerEventAsync("onclose", EventArgs.Empty);

        // Assert
        cut.FindAll(".new-secret").Should().HaveCount(isReplaced ? 0 : 1);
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

    private IRenderedComponent<SettingRow> RenderRow(Action<IRenderedComponent<SettingRow>>? onChanged = null)
    {
        IRenderedComponent<SettingRow>? cut = null;

        return cut = Render<SettingRow>(parameters => parameters
            .Add(row => row.State, StateOf(Old))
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
    private static void Change(IRenderedComponent<SettingRow> cut, int version) =>
        cut.Render(parameters => parameters.Add(row => row.State, StateOf(version)));

    private static SettingState StateOf(int version) =>
        new(Secret, version)
        {
            IsSet = true,
            IsOverridden = true,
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
