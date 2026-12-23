using Crawlstone.Features.ApiKeys.Pages;
using Crawlstone.Tests.Features.ApiKeys.Pages.Support;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Features.ApiKeys.Pages;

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

    [Theory]
    [InlineData("/jobs", false)]
    [InlineData("/api-keys?other=1", true)]
    public async Task Given_A_Navigation_From_The_Question_Only_One_To_Another_Page_Ends_It(string address, bool makes)
    {
        // Arrange
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/api-keys");
        var cut = await RenderEmptyAsync();
        await cut.ClickAsync("Issue key");
        await cut.TypeAsync(0, Key.Name);
        var submit = cut.LateSubmit();

        // Act
        await cut.InvokeAsync(() => navigation.NavigateTo(address));
        await cut.InvokeAsync(submit);
        var keys = await Keys.ListAsync(Ct);

        // Assert
        keys.Should().HaveCount(makes ? 1 : 0);
        cut.FindAll("dialog[data-state=open]").Should().HaveCount(makes ? 1 : 0);
    }

    [Fact]
    public async Task Given_Somebody_Who_Leaves_The_Rotation_A_Late_Submit_Changes_Nothing()
    {
        // Arrange
        var issued = await IssueAsync();
        var navigation = Services.GetRequiredService<NavigationManager>();
        var cut = await RenderListAsync();
        await cut.ChooseAsync("Rotate key");
        var submit = cut.LateSubmit();

        // Act
        await cut.InvokeAsync(() => navigation.NavigateTo("/jobs"));
        await cut.InvokeAsync(submit);

        // Assert
        var stored = await StoredAsync(issued.Id);
        stored.Hash.Should().Be(issued.Secret.Hash);
    }

    private static bool HoldsLinks(IRenderedComponent<ApiKeysPage> cut) =>
        cut.FindComponent<NavigationLock>().Instance.OnBeforeInternalNavigation.HasDelegate;
}
