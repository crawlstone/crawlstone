using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Features.ApiKeys.Pages;
using Crawlstone.Tests.Features.ApiKeys.Pages.Support;
using Crawlstone.Ui.Overlays.Dialogs;
using Crawlstone.Ui.Overlays.Toasts;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Features.ApiKeys.Pages;

// A change that runs keeps its dialog, however it was closed meanwhile, so that a failure is told
public class KeyChangeIsToldTests(ApiKeysPageFixture fixture) : ApiKeysPageTestBase(fixture)
{
    private const string Told = "Crawlstone couldn't save this.";

    [Theory]
    [InlineData("Rename")]
    [InlineData("Change limit")]
    [InlineData("Revoke key")]
    public async Task Given_A_Browser_That_Closes_The_Dialog_While_The_Change_Runs_A_Failure_Is_Told(string action)
    {
        // Arrange
        var cut = await OpenAsync(action);
        await using var held = await KeyTableLock.TakeAsync(Store, Ct);
        var change = ConfirmAsync(cut, action);

        // Act
        await cut.CloseDialogAsync();
        await held.FailAsync(change, Ct);

        // Assert
        cut.Dialog().Should().Contain(Told);
        cut.FindComponent<Dialog>().Instance.Open.Should().BeTrue();
        Services.GetRequiredService<ToastService>().Toasts.Should().BeEmpty();
    }

    [Theory]
    [InlineData("Rename")]
    [InlineData("Change limit")]
    [InlineData("Revoke key")]
    public async Task Given_A_Late_Cancel_While_The_Change_Runs_A_Failure_Is_Told(string action)
    {
        // Arrange
        var cut = await OpenAsync(action);
        var cancel = cut.LateClick("Cancel");
        await using var held = await KeyTableLock.TakeAsync(Store, Ct);
        var change = ConfirmAsync(cut, action);

        // Act
        await cut.InvokeAsync(cancel);
        await held.FailAsync(change, Ct);

        // Assert
        cut.Dialog().Should().Contain(Told);
        cut.FindComponent<Dialog>().Instance.Open.Should().BeTrue();
        Services.GetRequiredService<ToastService>().Toasts.Should().BeEmpty();
    }

    [Theory]
    [InlineData("Rename", "Couldn't rename the key")]
    [InlineData("Change limit", "Couldn't change the limit")]
    [InlineData("Revoke key", "Couldn't revoke the key")]
    public async Task Given_Somebody_Who_Left_While_The_Change_Runs_A_Failure_Is_Told_Once(string action, string title)
    {
        // Arrange
        var cut = await OpenAsync(action);
        await using var held = await KeyTableLock.TakeAsync(Store, Ct);
        var change = ConfirmAsync(cut, action);
        var toasts = Services.GetRequiredService<ToastService>();

        // Act
        await DisposeComponentsAsync();
        await held.FailAsync(change, Ct);

        // Assert
        toasts.Toasts.Should().ContainSingle();
        toasts.Toasts[0].Title.Should().Be(title);
        toasts.Toasts[0].Description.Should().Contain($"{Key.Name.Default}: {Told}");
    }

    [Fact]
    public async Task Given_Somebody_Who_Left_A_Refusal_Of_The_Change_Is_Told()
    {
        // Arrange
        var taken = $"{Key.Name.Default}-taken";
        var cut = await OpenAsync("Rename");
        await Keys.IssueAsync(new IssueApiKey(taken, null), Member, Ct);
        await cut.TypeAsync(0, taken);
        await using var held = await KeyTableLock.TakeBeforeReadingAsync(Store, Ct);
        var change = cut.SubmitAsync();
        var toasts = Services.GetRequiredService<ToastService>();

        // Act
        await DisposeComponentsAsync();
        await held.ReleaseAsync(Ct);
        await change;

        // Assert
        toasts.Toasts.Should().ContainSingle();
        toasts.Toasts[0].Title.Should().Be("Couldn't rename the key");
        toasts.Toasts[0].Description.Should().StartWith($"{Key.Name.Default}: ");
        toasts.Toasts[0].Description.Should().NotContain(Told);
    }

    private async Task<IRenderedComponent<ApiKeysPage>> OpenAsync(string action)
    {
        await IssueAsync();
        var cut = await RenderListAsync();
        await cut.ChooseAsync(action);
        if (action != "Revoke key") await cut.TypeAsync(0, "7");

        return cut;
    }

    private static Task ConfirmAsync(IRenderedComponent<ApiKeysPage> cut, string action) =>
        action == "Revoke key"
            ? cut.FindAll("dialog button").Single(button => button.TextContent.Trim() == action).ClickAsync(new())
            : cut.SubmitAsync();
}
