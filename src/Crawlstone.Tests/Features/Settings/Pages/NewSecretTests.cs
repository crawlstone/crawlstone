using AngleSharp.Dom;
using Crawlstone.Components.Secrets;
using Crawlstone.Engine.Features.Searching;
using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Features.Settings.Pages;
using Crawlstone.Tests.Features.Settings.Support;
using Crawlstone.Ui.Foundations.Buttons;
using Crawlstone.Ui.Overlays.Toasts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Tests.Features.Settings.Pages;

// What the row does with the dialog that keeps a new secret; its own rules are tested in Components/Secrets
public class NewSecretTests : ComponentTestBase
{
    private const int Old = 1;

    private static readonly SettingDefinition Secret = new(
        "Brave:ApiKey", [], typeof(BraveOptions).GetProperty(nameof(BraveOptions.ApiKey))!);

    private readonly FakeTimeProvider _time = new();

    private readonly StubSettingsEditor _editor = new() { Rotates = true };

    public NewSecretTests()
    {
        Services.AddSingleton<ISettingsEditor>(_editor);
        Services.AddSingleton<TimeProvider>(_time);
        Services.AddSingleton<ToastService>();
    }

    [Fact]
    public async Task Given_An_Open_Question_Leaving_Asks_And_Before_It_No_Link_Waits()
    {
        // Arrange
        var cut = RenderRow();
        var before = (AsksBeforeAReload(cut), HoldsLinks(cut));

        // Act
        await ClickAsync(cut, "Rotate secret");

        // Assert
        before.Should().Be((false, false));
        AsksBeforeAReload(cut).Should().BeTrue();
        HoldsLinks(cut).Should().BeTrue();
    }

    [Theory]
    [InlineData("Rotate secret")]
    [InlineData("Reset to default")]
    public async Task Given_A_Cancelled_Question_A_Late_Click_On_Its_Answer_Does_Nothing(string question)
    {
        // Arrange
        var cut = RenderRow();
        await ClickAsync(cut, question);
        var confirm = cut.FindComponents<Button>()
            .Single(button => button.Instance.Class == "setting-confirm")
            .Instance.OnClick;

        await cut.Find("dialog[data-state=open] .dialog-footer button").ClickAsync(new MouseEventArgs { Detail = 1 });

        // Act
        await cut.InvokeAsync(() => confirm.InvokeAsync(new MouseEventArgs()));

        // Assert
        _editor.Rotations.Should().BeEmpty();
        _editor.Resets.Should().Be(0);
    }

    [Fact]
    public async Task Given_A_Secret_On_Screen_A_Dismissal_Asks_For_The_Copy()
    {
        // Arrange
        var cut = RenderRow();
        await ClickAsync(cut, "Rotate secret");
        var confirming = cut.Find(".setting-confirm").ClickAsync(new MouseEventArgs { Detail = 1 });
        _editor.Rotations[0].SetResult("fake-new-secret");
        await confirming;

        // Act
        await cut.Find("dialog:has(.new-secret)").TriggerEventAsync("oncancel", EventArgs.Empty);

        // Assert
        cut.Find(".new-secret-held[role=alert]").TextContent.Should().Contain("Copy the secret, then choose");
    }

    [Fact]
    public async Task Given_A_Browser_That_Acknowledged_The_Warning_Saving_Over_It_Needs_No_Other_Answer()
    {
        // Arrange
        Services.AddSecrets();
        await Services.GetRequiredService<BrowserLine>().OnCircuitOpenedAsync(null!, Ct);
        JSInterop.SetupVoid("Date.now");
        var cut = RenderRow();
        await ClickAsync(cut, "Replace");
        cut.Find("input").Input("fake-secret");
        cut.Render(parameters => parameters.Add(row => row.State, StateOf(Old + 1)));
        await cut.InvokeAsync(() => _time.Advance(SettingRow.ReadingTime));

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        _editor.Versions.Should().Equal(Old + 1);
    }

    [Fact]
    public async Task Given_Somebody_Who_Leaves_The_Question_A_Late_Confirmation_Rotates_Nothing()
    {
        // Arrange
        var cut = RenderRow();
        await ClickAsync(cut, "Rotate secret");
        var navigation = Services.GetRequiredService<NavigationManager>();
        var confirm = cut.FindComponents<Button>()
            .Single(button => button.Instance.Class == "setting-confirm")
            .Instance.OnClick;

        // Act
        await cut.InvokeAsync(() => navigation.NavigateTo("/jobs"));
        var confirming = cut.InvokeAsync(() => confirm.InvokeAsync(new MouseEventArgs()));

        // Assert
        _editor.Rotations.Should().BeEmpty();
        confirming.IsCompleted.Should().BeTrue();
        cut.FindAll("dialog[data-state=open]").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Search_Under_The_Question_It_Stays_And_Its_Answer_Counts()
    {
        // Arrange
        var cut = RenderRow();
        var navigation = Services.GetRequiredService<NavigationManager>();
        await ClickAsync(cut, "Rotate secret");
        await cut.InvokeAsync(() => navigation.NavigateTo("/?q=signing secret"));
        var open = cut.FindAll("dialog[data-state=open]").Count;

        // Act
        var confirming = cut.Find(".setting-confirm").ClickAsync(new MouseEventArgs { Detail = 1 });
        _editor.Rotations[0].SetResult("fake-new-secret");
        await confirming;

        // Assert
        open.Should().Be(1);
        cut.Find(".new-secret-value").TextContent.Should().Be("fake-new-secret");
    }

    [Fact]
    public async Task Given_A_Search_Still_On_Its_Way_The_Answer_Rotates_Nothing_And_Closes_The_Question()
    {
        // Arrange
        var cut = RenderRow();
        await ClickAsync(cut, "Rotate secret");
        var held = cut.FindComponent<SecretLock>().Instance;
        await cut.InvokeAsync(() => held.OnLeaving.InvokeAsync("/?q=other"));

        // Act
        var confirming = cut.Find(".setting-confirm").ClickAsync(new MouseEventArgs { Detail = 1 });

        // Assert
        _editor.Rotations.Should().BeEmpty();
        confirming.IsCompleted.Should().BeTrue();
        cut.FindAll("dialog[data-state=open]").Should().BeEmpty();
    }

    private static SettingState StateOf(int version) =>
        new(Secret, version) { IsSet = true, IsOverridden = true, HasDefault = true };

    private IRenderedComponent<SettingRow> RenderRow() =>
        Render<SettingRow>(parameters => parameters
            .Add(row => row.State, StateOf(Old))
            .Add(row => row.By, new Caller(CallerKind.User, null, "Anna Gruber")));

    private static bool AsksBeforeAReload(IRenderedComponent<SettingRow> cut) =>
        cut.FindComponent<NavigationLock>().Instance.ConfirmExternalNavigation;

    private static bool HoldsLinks(IRenderedComponent<SettingRow> cut) =>
        cut.FindComponent<NavigationLock>().Instance.OnBeforeInternalNavigation.HasDelegate;

    private static Task ClickAsync(IRenderedComponent<SettingRow> cut, string text) =>
        cut.FindAll("button")
            .First(button => button.TextContent.Trim().StartsWith(text, StringComparison.Ordinal))
            .ClickAsync(new MouseEventArgs { Detail = 1 });
}
