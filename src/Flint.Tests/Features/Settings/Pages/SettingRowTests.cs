using AngleSharp.Dom;
using Flint.Components.Ui.Foundations;
using Flint.Components.Ui.Overlays;
using Flint.Features.Searching;
using Flint.Features.Settings;
using Flint.Features.Settings.Pages;
using Flint.Infrastructure.Callers;
using Flint.Infrastructure.Settings;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Flint.Tests.Features.Settings.Support;
using Flint.Tests.Testing.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Flint.Tests.Features.Settings.Pages;

// A setting never changed has version 0, which a shared host does not hand out twice
public class SettingRowTests : ComponentTestBase
{
    private static readonly SettingDefinition Concurrency = new(
        "Search:ScrapeConcurrency", [], typeof(SearchOptions).GetProperty(nameof(SearchOptions.ScrapeConcurrency))!);

    private static readonly SettingDefinition Secret = new(
        "Brave:ApiKey", [], typeof(BraveOptions).GetProperty(nameof(BraveOptions.ApiKey))!);

    private readonly StubSettingsEditor _editor = new() { Rotates = true };

    public SettingRowTests()
    {
        Services.AddSingleton<ISettingsEditor>(_editor);
        Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
        Services.AddSingleton<ToastService>();
    }

    [Fact]
    public void Given_A_Never_Changed_Setting_A_Change_From_Elsewhere_Warns_While_Typing()
    {
        // Arrange
        var cut = RenderRow();
        cut.Find("input").Input("7");

        // Act
        cut.Render(parameters => parameters.Add(row => row.State, StateOf(version: 1, value: "9")));

        // Assert
        cut.Find(".setting-elsewhere").TextContent.Should().Contain("Your input is kept.");
        cut.Find("input").GetAttribute("value").Should().Be("7");
    }

    [Fact]
    public void Given_A_Never_Changed_Setting_The_First_Render_Warns_Of_Nothing()
    {
        // Act
        var cut = RenderRow();

        // Assert
        cut.FindAll(".setting-elsewhere").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Two_Confirmations_Of_A_Rotation_It_Rotates_Once_And_Shows_The_Secret()
    {
        // Arrange
        var cut = RenderSecretRow();
        await ClickAsync(cut, "Rotate secret");
        var confirm = ConfirmOf(cut);

        // Act
        var first = cut.InvokeAsync(() => confirm.InvokeAsync(new MouseEventArgs()));
        var second = cut.InvokeAsync(() => confirm.InvokeAsync(new MouseEventArgs()));
        _editor.Rotations[0].SetResult("fake-new-secret");
        foreach (var later in _editor.Rotations.Skip(1)) later.SetResult(null);
        await Task.WhenAll(first, second);

        // Assert
        _editor.Rotations.Should().ContainSingle();
        cut.Find("dialog pre").TextContent.Should().Contain("fake-new-secret");
    }

    [Fact]
    public async Task Given_A_Shown_Secret_The_Second_Click_Of_A_Double_Click_Does_Not_Close_It()
    {
        // Arrange
        var cut = RenderSecretRow();
        await ClickAsync(cut, "Rotate secret");
        var rotation = cut.InvokeAsync(() => ConfirmOf(cut).InvokeAsync(new MouseEventArgs()));
        _editor.Rotations[0].SetResult("fake-new-secret");
        await rotation;

        // Act
        await ClickAsync(cut, "I have stored it", detail: 2);

        // Assert
        cut.Find("dialog pre").TextContent.Should().Contain("fake-new-secret");
    }

    [Fact]
    public async Task Given_A_Stored_Secret_Closing_It_Focuses_The_Rotate_Button()
    {
        // Arrange
        var cut = RenderSecretRow();
        var opener = Button(cut, "Rotate secret").ReferenceId;
        await ClickAsync(cut, "Rotate secret");
        var rotation = cut.InvokeAsync(() => ConfirmOf(cut).InvokeAsync(new MouseEventArgs()));
        _editor.Rotations[0].SetResult("fake-new-secret");
        await rotation;

        // Act
        await ClickAsync(cut, "I have stored it");
        await cut.FindAll("dialog")[^1].TriggerEventAsync("onclose", EventArgs.Empty);

        // Assert
        ((ElementReference)JSInterop.FocusCalls[^1].Arguments[0]!).Id.Should().Be(opener);
    }

    [Fact]
    public async Task Given_Two_Confirmations_Of_A_Secret_Reset_It_Resets_Once()
    {
        // Arrange
        _editor.Results.Enqueue(ResultOf(SettingOutcome.Saved));
        _editor.Results.Enqueue(ResultOf(SettingOutcome.Saved));
        var cut = RenderSecretRow();
        await ClickAsync(cut, "Reset to default");
        var confirm = ConfirmOf(cut);

        // Act
        await cut.InvokeAsync(() => confirm.InvokeAsync(new MouseEventArgs()));
        await cut.InvokeAsync(() => confirm.InvokeAsync(new MouseEventArgs()));

        // Assert
        _editor.Resets.Should().Be(1);
    }

    [Fact]
    public async Task Given_Two_Saves_Of_A_Secret_It_Saves_Once()
    {
        // Arrange
        _editor.Results.Enqueue(ResultOf(SettingOutcome.Saved));
        var cut = RenderSecretRow();
        await ClickAsync(cut, "Replace");
        cut.Find("input").Input("fake-secret");
        var form = cut.Find("form");

        // Act
        await form.SubmitAsync();
        await cut.Find("form").SubmitAsync();

        // Assert
        _editor.Changes.Should().Be(1);
    }

    [Fact]
    public async Task Given_A_Save_That_Met_A_Conflict_The_Second_Click_Does_Not_Save_Over_It()
    {
        // Arrange
        _editor.Results.Enqueue(ResultOf(SettingOutcome.Conflict));
        _editor.Results.Enqueue(ResultOf(SettingOutcome.Saved));
        var cut = RenderSecretRow();
        await ClickAsync(cut, "Replace");
        cut.Find("input").Input("fake-secret");
        await ClickAsync(cut, "Save");

        // Act
        await ClickAsync(cut, "Save over it", detail: 2);

        // Assert
        _editor.Changes.Should().Be(1);
    }

    private static SettingResult ResultOf(SettingOutcome outcome) =>
        new(outcome, new SettingState(Secret, 2), []);

    private IRenderedComponent<SettingRow> RenderSecretRow() =>
        Render<SettingRow>(parameters => parameters
            .Add(row => row.State, new SettingState(Secret, 1) { IsSet = true, IsOverridden = true })
            .Add(row => row.By, new Caller(CallerKind.User, null, "Anna Gruber")));

    private static IElement Button(IRenderedComponent<SettingRow> cut, string text) =>
        cut.FindAll("button").First(button => button.TextContent.Trim().StartsWith(text, StringComparison.Ordinal));

    private static Task ClickAsync(IRenderedComponent<SettingRow> cut, string text, int detail = 1) =>
        Button(cut, text).ClickAsync(new MouseEventArgs { Detail = detail });

    // Held, as the browser may deliver a second click after the dialog's content went away
    private static EventCallback<MouseEventArgs> ConfirmOf(IRenderedComponent<SettingRow> cut) =>
        cut.FindComponents<Button>().Single(button => button.Instance.Class == "setting-confirm").Instance.OnClick;

    private IRenderedComponent<SettingRow> RenderRow() =>
        Render<SettingRow>(parameters => parameters
            .Add(row => row.State, StateOf(version: 0, value: "5"))
            .Add(row => row.By, new Caller(CallerKind.User, null, "Anna Gruber")));

    private static SettingState StateOf(int version, string value) =>
        new(Concurrency, version)
        {
            Value = value,
            Default = "5"
        };
}
