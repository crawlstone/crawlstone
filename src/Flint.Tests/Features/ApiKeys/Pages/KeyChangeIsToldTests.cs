using Flint.Components.Ui.Overlays;
using Flint.Features.ApiKeys.Pages;
using Flint.Tests.Features.ApiKeys.Pages.Support;

namespace Flint.Tests.Features.ApiKeys.Pages;

// A change that runs keeps its dialog, however it was closed meanwhile, so that a failure is told
public class KeyChangeIsToldTests(ApiKeysPageFixture fixture) : ApiKeysPageTestBase(fixture)
{
    private const string Told = "Flint couldn't save this.";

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
