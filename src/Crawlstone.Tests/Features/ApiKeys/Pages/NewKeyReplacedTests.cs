using AngleSharp.Dom;
using Crawlstone.Components.Secrets;
using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Infrastructure.Live;
using Crawlstone.Features.ApiKeys.Pages;
using Crawlstone.Tests.Features.ApiKeys.Pages.Support;
using Crawlstone.Ui.Overlays.Dialogs;

namespace Crawlstone.Tests.Features.ApiKeys.Pages;

// A new key that somebody else ended while it was on screen is worth nothing, and may go without a copy
public class NewKeyReplacedTests(ApiKeysPageFixture fixture) : ApiKeysPageTestBase(fixture)
{
    [Theory]
    [InlineData(true, "Someone revoked this key in the meantime")]
    [InlineData(false, "Someone rotated this key again in the meantime")]
    public async Task Given_A_New_Key_Somebody_Ended_It_Says_So_And_Closes(bool isRevoked, string expected)
    {
        // Arrange
        var cut = await RotateAsync();
        await EndAsync(cut, isRevoked);
        await cut.InvokeAsync(() => Fixture.Clock.Advance(SecretDialog.ReadingTime));
        var note = cut.Find(".key-secret-replaced[role=alert]").TextContent;

        // Act
        await cut.InvokeAsync(() => cut.Find(".dialog-footer button").ClickAsync(new()));

        // Assert
        note.Should().Contain(expected);
        cut.FindComponent<Dialog>().Instance.Open.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Close_From_Before_The_News_Showed_The_Key_Stays()
    {
        // Arrange
        var cut = await RotateAsync();
        JSInterop.SetupVoid("Date.now", _ => true);
        await EndAsync(cut, isRevoked: false);

        // Act
        await cut.InvokeAsync(() => cut.Find(".dialog-footer button").ClickAsync(new()));

        // Assert
        cut.FindComponent<Dialog>().Instance.Open.Should().BeTrue();
    }

    private async Task<IRenderedComponent<ApiKeysPage>> RotateAsync()
    {
        await IssueAsync();
        var cut = await RenderListAsync();
        await cut.ChooseAsync("Rotate key");
        await cut.SubmitAsync();
        await cut.WaitForStateAsync(() => cut.FindAll(".key-secret-value").Count == 1, Timeouts.Render);

        return cut;
    }

    private async Task EndAsync(IRenderedComponent<ApiKeysPage> cut, bool isRevoked)
    {
        var keys = await Keys.ListAsync(Ct);
        var key = keys[0].Key;

        await (isRevoked
            ? Keys.RevokeAsync(key, Member, Ct)
            : Keys.RotateAsync(key, TimeSpan.Zero, Member, Ct));

        Feed.Publish(new LiveUpdate(ApiKeyAdministration.LiveTopic));
        Fixture.Clock.Advance(TimeSpan.FromMilliseconds(200));
        await cut.WaitForStateAsync(() => cut.FindAll(".key-secret-replaced").Count == 1, Timeouts.Render);
    }
}
