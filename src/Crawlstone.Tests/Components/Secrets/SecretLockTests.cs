using Crawlstone.Common.Secrets;
using Crawlstone.Components.Secrets;
using Crawlstone.Tests.Components.Secrets.Support;
using Microsoft.AspNetCore.Components.Routing;

namespace Crawlstone.Tests.Components.Secrets;

public class SecretLockTests : SecretTestBase
{
    [Fact]
    public async Task Given_No_Secret_Leaving_Is_Free()
    {
        // Arrange
        var cut = RenderLock(Keeper);
        var asks = AsksBeforeAReload(cut);

        // Act
        await LeaveAsync(cut);

        // Assert
        asks.Should().BeFalse();
        Navigation.Uri.Should().EndWith("/jobs");
    }

    [Fact]
    public void Given_An_Open_Question_A_Reload_Asks()
    {
        // Act
        var cut = Render<SecretLock>(parameters => parameters
            .Add(held => held.Keeper, Keeper)
            .Add(held => held.Asking, true));

        // Assert
        Holds(cut).Should().BeTrue();
        AsksBeforeAReload(cut).Should().BeTrue();
    }

    [Fact]
    public async Task Given_An_Open_Question_Leaving_Is_Free_And_Told_With_The_Address()
    {
        // Arrange
        var left = new List<string>();
        var cut = Render<SecretLock>(parameters => parameters
            .Add(held => held.Keeper, Keeper)
            .Add(held => held.Asking, true)
            .Add(held => held.OnLeaving, left.Add));

        // Act
        await LeaveAsync(cut);

        // Assert
        left.Should().Equal("/jobs");
        Navigation.Uri.Should().EndWith("/jobs");
    }

    [Fact]
    public async Task Given_A_Lock_That_Is_Gone_With_Its_Page_No_Secret_Is_Made()
    {
        // Arrange
        RenderLock(Keeper);

        // Act
        await DisposeComponentsAsync();
        await Keeper.MakeAsync(() => Task.FromResult<string?>(Secret));

        // Assert
        Keeper.IsShowing.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Secret_On_Its_Way_Leaving_Is_Held()
    {
        // Arrange
        var made = new TaskCompletionSource<string?>();
        var cut = RenderLock(Keeper);
        var before = Navigation.Uri;
        var making = cut.InvokeAsync(() => Keeper.MakeAsync(() => made.Task));

        // Act
        await LeaveAsync(cut);
        var asks = AsksBeforeAReload(cut);
        made.SetResult(Secret);
        await making;

        // Assert
        asks.Should().BeTrue();
        Navigation.Uri.Should().Be(before);
    }

    [Fact]
    public async Task Given_A_Secret_On_Screen_Leaving_Is_Held_And_The_Note_Asked_For()
    {
        // Arrange
        var cut = RenderLock(Keeper);
        var before = Navigation.Uri;
        await MakeAsync(cut);

        // Act
        await LeaveAsync(cut);

        // Assert
        Keeper.IsHeldBack.Should().BeTrue();
        Navigation.Uri.Should().Be(before);
        AsksBeforeAReload(cut).Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Stored_Secret_Leaving_Is_Free()
    {
        // Arrange
        var cut = RenderLock(Keeper);
        await MakeAsync(cut);
        await cut.InvokeAsync(Keeper.CopyTried);
        await cut.InvokeAsync(Keeper.PutAway);
        var asks = AsksBeforeAReload(cut);

        // Act
        await LeaveAsync(cut);

        // Assert
        asks.Should().BeFalse();
        Navigation.Uri.Should().EndWith("/jobs");
    }

    [Fact]
    public async Task Given_A_Secret_Known_To_Be_Replaced_Leaving_Is_Free()
    {
        // Arrange
        var cut = RenderLock(Keeper);
        await MakeAsync(cut);
        await cut.InvokeAsync(() => Keeper.Replaced(true));
        await cut.InvokeAsync(Keeper.ReplacementShown);

        // Act
        await LeaveAsync(cut);

        // Assert
        Navigation.Uri.Should().EndWith("/jobs");
    }

    [Fact]
    public async Task Given_A_Keeper_That_Comes_Later_Its_Secret_Is_Held_Too()
    {
        // Arrange
        var cut = RenderLock(null);
        cut.Render(parameters => parameters.Add(held => held.Keeper, Keeper));

        // Act
        await MakeAsync(cut);

        // Assert
        AsksBeforeAReload(cut).Should().BeTrue();
    }

    [Fact]
    public async Task Given_Nothing_To_Lose_No_Link_Waits_For_The_Server()
    {
        // Arrange
        var cut = RenderLock(Keeper);
        var before = Holds(cut);

        // Act
        await MakeAsync(cut);
        var meanwhile = Holds(cut);
        await cut.InvokeAsync(Keeper.CopyTried);
        await cut.InvokeAsync(Keeper.PutAway);

        // Assert
        before.Should().BeFalse();
        meanwhile.Should().BeTrue();
        Holds(cut).Should().BeFalse();
    }

    private static bool Holds(IRenderedComponent<SecretLock> cut) =>
        cut.FindComponent<NavigationLock>().Instance.OnBeforeInternalNavigation.HasDelegate;

    private IRenderedComponent<SecretLock> RenderLock(SecretKeeper? keeper) =>
        Render<SecretLock>(parameters => parameters.Add(held => held.Keeper, keeper));

    private Task MakeAsync(IRenderedComponent<SecretLock> cut) =>
        cut.InvokeAsync(() => Keeper.MakeAsync(() => Task.FromResult<string?>(Secret)));

    private Task LeaveAsync(IRenderedComponent<SecretLock> cut) =>
        cut.InvokeAsync(() => Navigation.NavigateTo("/jobs"));

    private static bool AsksBeforeAReload(IRenderedComponent<SecretLock> cut) =>
        cut.FindComponent<NavigationLock>().Instance.ConfirmExternalNavigation;
}
