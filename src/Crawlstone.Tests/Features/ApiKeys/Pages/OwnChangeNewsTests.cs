using Crawlstone.Features.ApiKeys.Pages;
using Crawlstone.Tests.Features.ApiKeys.Pages.Support;

namespace Crawlstone.Tests.Features.ApiKeys.Pages;

// The list can show a dialog's own change before the change has answered, since it is told as soon as it is saved
public class OwnChangeNewsTests(ApiKeysPageFixture fixture) : ApiKeysPageTestBase(fixture)
{
    [Fact]
    public async Task Given_The_List_Shows_The_Own_Rename_Before_It_Answers_No_News_Is_Told()
    {
        // Arrange
        var issued = await IssueAsync();
        var cut = await RenderListAsync();
        await cut.ChooseAsync("Rename");
        await cut.TypeAsync(0, Key.Name.Updated);
        var renamed = (await StoredAsync(issued.Id)) with { Name = Key.Name.Updated };
        await using var held = await KeyTableLock.TakeAsync(Store, Ct);
        var change = cut.SubmitAsync();

        // Act
        cut.FindComponent<RenameKeyDialog>().Render(dialog => dialog.Add(d => d.Key, renamed));
        var shown = cut.Dialog();
        await held.ReleaseAsync(Ct);
        await change;

        // Assert
        shown.Should().NotContain("in the meantime");
    }

    [Fact]
    public async Task Given_The_List_Shows_The_Own_Revocation_Before_It_Answers_No_News_Is_Told()
    {
        // Arrange
        var issued = await IssueAsync();
        var cut = await RenderListAsync();
        await cut.ChooseAsync("Revoke key");
        var revoked = (await StoredAsync(issued.Id)) with { RevokedAt = Fixture.Clock.GetUtcNow() };
        await using var held = await KeyTableLock.TakeAsync(Store, Ct);
        var change = cut.ConfirmAsync("Revoke key");

        // Act
        cut.FindComponent<RevokeKeyDialog>().Render(dialog => dialog.Add(d => d.Key, revoked));
        var shown = cut.Dialog();
        await held.ReleaseAsync(Ct);
        await change;

        // Assert
        shown.Should().NotContain("in the meantime");
    }
}
