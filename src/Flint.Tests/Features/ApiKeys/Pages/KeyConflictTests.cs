using Flint.Features.ApiKeys;
using Flint.Features.ApiKeys.Pages;
using Flint.Infrastructure.Live;
using Flint.Tests.Features.ApiKeys.Pages.Support;
using Flint.Tests.Features.ApiKeys.Support;

namespace Flint.Tests.Features.ApiKeys.Pages;

public class KeyConflictTests(ApiKeysPageFixture fixture) : ApiKeysPageTestBase(fixture)
{
    [Theory]
    [InlineData("Rotate key")]
    [InlineData("Revoke key")]
    public async Task Given_A_Key_Somebody_Else_Just_Rotated_Their_New_Key_Goes_On_Working(string action)
    {
        // Arrange
        var issued = await IssueAsync();
        var cut = await RenderListAsync();
        await cut.ChooseAsync(action);
        var theirs = await Keys.RotateAsync(issued.Id, TimeSpan.Zero, Member, Ct);

        // Act
        await cut.ConfirmAsync(action);

        // Assert
        var stored = await StoredAsync(issued.Id);
        stored.Hash.Should().Be(theirs.Secret.Hash);
        stored.RevokedAt.Should().BeNull();
        cut.Find("dialog [role=alert]").TextContent.Should().Contain("Someone rotated this key in the meantime.");
    }

    [Theory]
    [InlineData("Rotate key")]
    [InlineData("Revoke key")]
    public async Task Given_A_Click_Sent_Before_The_News_Was_Seen_It_Counts_For_The_Key_That_Was_Shown(string action)
    {
        // Arrange
        var issued = await IssueAsync();
        var cut = await RenderListAsync();
        await cut.ChooseAsync(action);
        var answer = JSInterop.SetupVoid("Date.now", _ => true);
        var theirs = await Keys.RotateAsync(issued.Id, TimeSpan.Zero, Member, Ct);
        await NewsAsync(cut, theirs);

        // Act
        var confirming = cut.ConfirmAsync(action);
        await cut.InvokeAsync(() => answer.SetVoidResult());
        await confirming;

        // Assert
        var stored = await StoredAsync(issued.Id);
        stored.Hash.Should().Be(theirs.Secret.Hash);
        stored.RevokedAt.Should().BeNull();
    }

    [Theory]
    [InlineData("Rotate key")]
    [InlineData("Revoke key")]
    public async Task Given_A_Refusal_That_Was_Seen_The_Next_Click_Counts(string action)
    {
        // Arrange
        var issued = await IssueAsync();
        var cut = await RenderListAsync();
        await cut.ChooseAsync(action);
        var theirs = await Keys.RotateAsync(issued.Id, TimeSpan.Zero, Member, Ct);
        await cut.ConfirmAsync(action);

        // Act
        await cut.ConfirmAsync(action);

        // Assert
        var stored = await StoredAsync(issued.Id);
        (stored.Hash != theirs.Secret.Hash || stored.RevokedAt is not null).Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Name_Somebody_Else_Just_Gave_It_Is_Not_Overwritten()
    {
        // Arrange
        var issued = await IssueAsync();
        var cut = await RenderListAsync();
        await cut.ChooseAsync("Rename");
        await Keys.RenameAsync(issued.Id, "Theirs", Member, Ct);

        // Act
        await cut.TypeAsync(0, "Mine");
        await cut.SubmitAsync();

        // Assert
        (await StoredAsync(issued.Id)).Name.Should().Be("Theirs");
        cut.Dialog().Should().Contain("Someone renamed it to Theirs in the meantime.");
    }

    [Fact]
    public async Task Given_A_Limit_Somebody_Else_Just_Set_It_Is_Not_Overwritten()
    {
        // Arrange
        var issued = await IssueAsync();
        var cut = await RenderListAsync();
        await cut.ChooseAsync("Change limit");
        await Keys.ChangeLimitAsync(issued.Id, 77, Member, Ct);

        // Act
        await cut.TypeAsync(0, "88");
        await cut.SubmitAsync();

        // Assert
        (await StoredAsync(issued.Id)).RequestsPerMinute.Should().Be(77);
        cut.Dialog().Should().Contain("Someone changed the limit to 77 per minute in the meantime.");
    }

    // The page has the news and has sent it, but the browser has not answered yet
    private async Task NewsAsync(IRenderedComponent<ApiKeysPage> cut, IssuedApiKey theirs)
    {
        Feed.Publish(new LiveUpdate("api-keys"));
        Fixture.Clock.Advance(TimeSpan.FromMilliseconds(200));
        await cut.WaitForStateAsync(() => cut.Table().Contains(theirs.Secret.LastFour), Timeouts.Render);
    }
}
