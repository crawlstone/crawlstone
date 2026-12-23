using Flint.Features.ApiKeys.Pages;
using Flint.Tests.Features.ApiKeys.Pages.Support;
using Microsoft.AspNetCore.Components.Routing;

namespace Flint.Tests.Features.ApiKeys.Pages;

// A link waits for the server only while a dialog that makes a key is open
public class LeavingApiKeysTests(ApiKeysPageFixture fixture) : ApiKeysPageTestBase(fixture)
{
    [Theory]
    [InlineData("Rotate key", true)]
    [InlineData("Rename", false)]
    public async Task Given_An_Open_Dialog_Links_Wait_Only_When_It_Makes_A_Key(string action, bool waits)
    {
        // Arrange
        await IssueAsync();
        var cut = await RenderListAsync();
        var before = HoldsLinks(cut);

        // Act
        await cut.ChooseAsync(action);
        var meanwhile = HoldsLinks(cut);
        await cut.ClickAsync("Cancel");
        await cut.CloseDialogAsync();

        // Assert
        before.Should().BeFalse();
        meanwhile.Should().Be(waits);
        HoldsLinks(cut).Should().BeFalse();
    }

    [Theory]
    [InlineData("Rename")]
    [InlineData("Change limit")]
    [InlineData("Revoke key")]
    public async Task Given_A_Cancelled_Dialog_A_Late_Answer_Changes_Nothing(string action)
    {
        // Arrange
        var issued = await IssueAsync();
        var cut = await RenderListAsync();
        await cut.ChooseAsync(action);
        if (action != "Revoke key") await cut.TypeAsync(0, "7");
        var answer = action == "Revoke key"
            ? cut.LateClick(action)
            : cut.LateSubmit();
        var before = await StoredAsync(issued.Id);
        await cut.ClickAsync("Cancel");

        // Act
        await cut.InvokeAsync(answer);

        // Assert
        var stored = await StoredAsync(issued.Id);
        stored.Should().BeEquivalentTo(before);
    }

    private static bool HoldsLinks(IRenderedComponent<ApiKeysPage> cut) =>
        cut.FindComponent<NavigationLock>().Instance.OnBeforeInternalNavigation.HasDelegate;
}
