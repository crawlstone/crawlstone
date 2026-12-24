using Crawlstone.Engine.Infrastructure.Live;
using Crawlstone.Tests.Features.ApiKeys.Pages.Support;
using Crawlstone.Tests.Features.ApiKeys.Support;
using Crawlstone.Tests.Testing.Design.Overlays;

namespace Crawlstone.Tests.Features.ApiKeys.Pages;

public class RenameKeyDialogTests(ApiKeysPageFixture fixture) : ApiKeysPageTestBase(fixture)
{
    [Fact]
    public async Task Renames_The_Key()
    {
        // Arrange
        var issued = await IssueAsync();
        var cut = await RenderListAsync();
        await cut.ChooseAsync("Rename");
        await cut.TypeAsync(0, Key.Name.Updated);

        // Act
        await cut.SubmitAsync();
        await cut.WaitForStateAsync(() => cut.Table().Contains(Key.Name.Updated), Timeouts.Render);
        var stored = await StoredAsync(issued.Id);

        // Assert
        stored.Name.Should().Be(Key.Name.Updated);
    }

    [Fact]
    public async Task Given_A_Key_Revoked_Meanwhile_It_Says_So_And_Keeps_What_Was_Typed()
    {
        // Arrange
        var issued = await IssueAsync();
        var cut = await RenderListAsync();
        await cut.ChooseAsync("Rename");
        await cut.TypeAsync(0, Key.Name.Updated);
        await Keys.RevokeAsync(issued.Id, Member, Ct);

        // Act
        Feed.Publish(new LiveUpdate("api-keys"));
        Fixture.Clock.Advance(TimeSpan.FromMilliseconds(200));
        await cut.WaitForStateAsync(() => cut.Dialog().Contains("revoked in the meantime"), Timeouts.Render);

        // Assert
        cut.Find("dialog input").GetAttribute("value").Should().Be(Key.Name.Updated);
        cut.Find("dialog button[type=submit]").HasAttribute("disabled").Should().BeTrue();
    }

    [Theory]
    [InlineData("Rename")]
    [InlineData("Change limit")]
    public async Task Given_A_Key_Revoked_Meanwhile_Focus_Goes_To_The_Header_Button(string action)
    {
        // Arrange
        var issued = await IssueAsync();
        var cut = RenderPage();
        var header = cut.HeaderButtonReference();
        await cut.WaitForStateAsync(() => cut.FindAll("tbody tr").Count > 0, Timeouts.Render);
        await cut.ChooseAsync(action);
        await Keys.RevokeAsync(issued.Id, Member, Ct);
        Feed.Publish(new LiveUpdate("api-keys"));
        Fixture.Clock.Advance(TimeSpan.FromSeconds(1));
        await cut.WaitForStateAsync(() => cut.Table().Contains("Revoked"), Timeouts.Render);

        // Act
        await cut.ClickAsync("Cancel");
        await cut.CloseDialogAsync();

        // Assert
        JSInterop.Assert.LastFocusOn(header);
    }
}
