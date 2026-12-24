using AngleSharp.Dom;
using Crawlstone.Engine.Features.Searching;
using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Features.Settings.Pages;
using Crawlstone.Tests.Features.Settings.Support;
using Crawlstone.Ui.Forms.Selects;
using Crawlstone.Ui.Forms.TextInputs;
using Crawlstone.Ui.Foundations.Buttons;
using Crawlstone.Ui.Overlays.Toasts;
using Crawlstone.Ui.Primitives.Focus;
using Crawlstone.Tests.Testing.Design.Overlays;
using Crawlstone.Tests.Testing.Extensions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Tests.Features.Settings.Pages;

// A setting never changed has version 0, which a shared host does not hand out twice
public class SettingRowTests : ComponentTestBase
{
    private static readonly SettingDefinition Concurrency = new(
        "Search:ScrapeConcurrency", [], typeof(SearchOptions).GetProperty(nameof(SearchOptions.ScrapeConcurrency))!);

    private static readonly SettingDefinition Secret = new(
        "Brave:ApiKey", [], typeof(BraveOptions).GetProperty(nameof(BraveOptions.ApiKey))!);

    private readonly StubSettingsEditor _editor = new() { Rotates = true };

    private readonly BunitJSModuleInterop _focus;

    public SettingRowTests()
    {
        _focus = JSInterop.SetupModule(FocusModule.ModulePath);
        _focus.Mode = JSRuntimeMode.Loose;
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
        cut.Find(".new-secret-value").TextContent.Should().Contain("fake-new-secret");
    }

    [Fact]
    public async Task Given_A_New_Secret_It_Cannot_Be_Put_Away_Before_A_Copy()
    {
        // Act
        var cut = await RotateSecretRowAsync();

        // Assert
        Button(cut, "I have stored it").HasAttribute("disabled").Should().BeTrue();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Given_A_Tried_Copy_The_Secret_Can_Be_Put_Away(bool worked)
    {
        // Arrange
        var clipboard = JSInterop.SetupModule("./_content/Crawlstone.Ui/js/clipboard.js");
        clipboard.Setup<bool>("writeText", _ => true).SetResult(worked);
        var cut = await RotateSecretRowAsync();

        // Act
        await ClickAsync(cut, "Copy");

        // Assert
        Button(cut, "I have stored it").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Rotation_Under_Way_Its_Dialog_Stays_And_The_Secret_Shows()
    {
        // Arrange
        var cut = RenderSecretRow();
        await ClickAsync(cut, "Rotate secret");
        var confirm = ConfirmOf(cut);
        var rotation = cut.InvokeAsync(() => confirm.InvokeAsync(new MouseEventArgs()));

        // Act
        await ClickAsync(cut, "Cancel");
        await cut.FindAll("dialog")[^2].TriggerEventAsync("onclose", EventArgs.Empty);
        var held = cut.FindAll("dialog[data-state=open]").Count;
        _editor.Rotations[0].SetResult("fake-new-secret");
        await rotation;

        // Assert
        held.Should().Be(1);
        cut.Find(".new-secret-value").TextContent.Should().Be("fake-new-secret");
    }

    [Fact]
    public async Task Given_A_Shown_Secret_A_Closed_Dialog_Opens_Again()
    {
        // Arrange
        var cut = await RotateSecretRowAsync();

        // Act
        await cut.FindAll("dialog")[^1].TriggerEventAsync("onclose", EventArgs.Empty);

        // Assert
        cut.FindAll("dialog")[^1].GetAttribute("data-state").Should().Be("open");
        cut.Find(".new-secret-value").TextContent.Should().Be("fake-new-secret");
    }

    [Fact]
    public async Task Given_A_New_Secret_The_Copy_Button_Has_The_Focus()
    {
        // Arrange
        var cut = RenderSecretRow();
        await ClickAsync(cut, "Rotate secret");
        var confirm = ConfirmOf(cut);
        var rotation = cut.InvokeAsync(() => confirm.InvokeAsync(new MouseEventArgs()));

        var copy = "";
        cut.OnMarkupUpdated += (_, _) => copy = CreatedCopyButton(cut) ?? copy;

        // Act
        _editor.Rotations[0].SetResult("fake-new-secret");
        await rotation;

        // Assert
        cut.WaitForAssertion(() => ((ElementReference)JSInterop.FocusCalls[^1].Arguments[0]!).Id.Should().Be(copy));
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
        await ClickAsync(cut, "Copy");

        // Act
        await ClickAsync(cut, "I have stored it");
        await cut.FindAll("dialog")[^1].TriggerEventAsync("onclose", EventArgs.Empty);

        // Assert
        FocusMoves[^1].Should().Be(opener);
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
    public async Task Given_A_Refused_Save_Focus_Goes_Back_Once_The_Field_Takes_It()
    {
        // Arrange
        _editor.Results.Enqueue(ResultOf(SettingOutcome.Refused));
        var reread = new TaskCompletionSource();
        var cut = RenderSecretRow(() => reread.Task);
        await ClickAsync(cut, "Replace");
        cut.Find("input").Input("fake-secret");
        var field = cut.FindComponent<Input>().ReferenceId;
        var before = FocusMoves.Length;
        var saving = cut.Find("form").SubmitAsync();

        // Act
        cut.Render(parameters => parameters.Add(row => row.SectionVersion, 1));
        var meanwhile = FocusMoves.Length - before;
        reread.SetResult();
        await saving;

        // Assert
        meanwhile.Should().Be(0);
        FocusMoves[^1].Should().Be(field);
    }

    [Fact]
    public async Task Given_A_Save_That_Threw_Focus_Goes_Back_To_The_Field()
    {
        // Arrange
        var cut = RenderSecretRow();
        await ClickAsync(cut, "Replace");
        cut.Find("input").Input("fake-secret");
        var field = cut.FindComponent<Input>().ReferenceId;
        var before = FocusMoves.Length;

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        FocusMoves.Should().HaveCount(before + 1);
        FocusMoves[^1].Should().Be(field);
    }

    // The script leaves a focus alone that is outside the row, so every move names its row
    [Fact]
    public async Task Given_A_Save_The_Focus_Is_Moved_Only_From_The_Row()
    {
        // Arrange
        _editor.Results.Enqueue(ResultOf(SettingOutcome.Saved));
        var cut = RenderSecretRow();
        var row = cut.Find(".setting-row").GetAttribute("blazor:elementReference");
        await ClickAsync(cut, "Replace");
        cut.Find("input").Input("fake-secret");
        var before = JSInterop.FocusCalls.Count;

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        JSInterop.FocusCalls.Should().HaveCount(before);
        var home = (ElementReference)_focus.Invocations["focusFrom"][^1].Arguments[0]!;
        home.Id.Should().Be(row);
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

    [Fact]
    public async Task Given_A_Rotation_Under_Way_Leaving_Is_Held()
    {
        // Arrange
        var cut = RenderSecretRow();
        await ClickAsync(cut, "Rotate secret");
        var confirm = ConfirmOf(cut);
        var rotation = cut.InvokeAsync(() => confirm.InvokeAsync(new MouseEventArgs()));
        var navigation = Services.GetRequiredService<NavigationManager>();
        var before = navigation.Uri;

        // Act
        await cut.InvokeAsync(() => navigation.NavigateTo("/jobs"));
        var asks = AsksBeforeAReload(cut);
        _editor.Rotations[0].SetResult("fake-new-secret");
        await rotation;

        // Assert
        navigation.Uri.Should().Be(before);
        asks.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Secret_On_Screen_Leaving_Is_Held_And_Asks_For_The_Copy()
    {
        // Arrange
        var cut = await RotateSecretRowAsync();
        var navigation = Services.GetRequiredService<NavigationManager>();
        var before = navigation.Uri;

        // Act
        await cut.InvokeAsync(() => navigation.NavigateTo("/jobs"));

        // Assert
        navigation.Uri.Should().Be(before);
        AsksBeforeAReload(cut).Should().BeTrue();
        cut.FindAll(".new-secret-held[role=alert]").Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Stored_Secret_Leaving_Is_Free()
    {
        // Arrange
        var cut = await RotateSecretRowAsync();
        await ClickAsync(cut, "Copy");
        await ClickAsync(cut, "I have stored it");
        var navigation = Services.GetRequiredService<NavigationManager>();

        // Act
        await cut.InvokeAsync(() => navigation.NavigateTo("/jobs"));

        // Assert
        navigation.Uri.Should().EndWith("/jobs");
        AsksBeforeAReload(cut).Should().BeFalse();
    }

    [Theory]
    [InlineData(true, true, "Reset to default")]
    [InlineData(false, true, "Reset to default")]
    [InlineData(false, false, "Remove")]
    [InlineData(true, false, null)]
    public void Given_A_Stored_Secret_It_Can_Only_Go_Back_To_What_There_Is(
        bool rotates, bool hasDefault, string? button)
    {
        // Arrange
        _editor.Rotates = rotates;

        // Act
        var cut = RenderStoredSecretRow(hasDefault);

        // Assert
        cut.FindAll(".setting-meta button")
            .Select(found => found.FirstChild!.TextContent.Trim())
            .Should().Equal(button is null ? [] : [button]);
    }

    [Theory]
    [InlineData(
        true, "Reset to default", "Reset Brave API key to default?", "The one Crawlstone was started with applies.")]
    [InlineData(false, "Remove", "Remove Brave API key?", "Nothing takes its place.")]
    public async Task Given_The_Question_About_A_Secret_It_Names_The_Effect(
        bool hasDefault, string button, string title, string effect)
    {
        // Arrange
        _editor.Rotates = false;
        var cut = RenderStoredSecretRow(hasDefault);

        // Act
        await ClickAsync(cut, button);

        // Assert
        cut.Find("dialog[data-state=open]").TextContent.Should().ContainAll(title, effect);
        cut.Find(".setting-confirm").TextContent.Trim().Should().Be(button);
    }

    [Fact]
    public async Task Given_A_Test_Its_Button_Stands_In_The_Row_And_Is_Off_While_Something_Is_Unsaved()
    {
        // Arrange
        _editor.Test = new StubSettingsTest(Secret.Path);
        var cut = RenderSecretRow();
        var before = Button(cut, "Test Brave").HasAttribute("disabled");

        // Act
        await ClickAsync(cut, "Replace");

        // Assert
        before.Should().BeFalse();
        Button(cut, "Test Brave").HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public void Given_A_Test_Of_Another_Setting_The_Row_Has_No_Button_For_It()
    {
        // Arrange
        _editor.Test = new StubSettingsTest("Search:Serper:ApiKey");

        // Act
        var cut = RenderSecretRow();

        // Assert
        cut.FindAll(".setting-test").Should().BeEmpty();
    }

    // What the script was asked to focus, whether or not the browser let it
    private string[] FocusMoves =>
        [.. _focus.Invocations["focusFrom"].Select(call => ((ElementReference)call.Arguments[1]!).Id)];

    private static bool AsksBeforeAReload(IRenderedComponent<SettingRow> cut) =>
        cut.FindComponent<NavigationLock>().Instance.ConfirmExternalNavigation;

    private async Task<IRenderedComponent<SettingRow>> RotateSecretRowAsync()
    {
        var cut = RenderSecretRow();
        await ClickAsync(cut, "Rotate secret");
        var rotation = cut.InvokeAsync(() => ConfirmOf(cut).InvokeAsync(new MouseEventArgs()));
        _editor.Rotations[0].SetResult("fake-new-secret");
        await rotation;

        return cut;
    }

    // Only the render that creates the button holds its reference id
    private static string? CreatedCopyButton(IRenderedComponent<SettingRow> cut) =>
        cut.FindAll(".new-secret button").FirstOrDefault()?.ReferenceId is { Length: > 0 } id
            ? id
            : null;

    private static SettingResult ResultOf(SettingOutcome outcome) =>
        new(outcome, new SettingState(Secret, 2), []);

    private IRenderedComponent<SettingRow> RenderSecretRow(Func<Task>? changed = null) =>
        RenderStoredSecretRow(hasDefault: true, changed);

    private IRenderedComponent<SettingRow> RenderStoredSecretRow(bool hasDefault, Func<Task>? changed = null)
    {
        var state = new SettingState(Secret, 1)
        {
            HasDefault = hasDefault,
            IsSet = true,
            IsOverridden = true
        };

        return Render<SettingRow>(parameters => parameters
            .Add(row => row.State, state)
            .Add(row => row.By, new Caller(CallerKind.User, null, "Anna Gruber"))
            .Add(row => row.Changed, changed ?? (() => Task.CompletedTask)));
    }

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
