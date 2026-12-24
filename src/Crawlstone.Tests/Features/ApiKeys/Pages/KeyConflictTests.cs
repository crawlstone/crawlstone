using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Infrastructure.Live;
using Crawlstone.Features.ApiKeys.Pages;
using Crawlstone.Tests.Features.ApiKeys.Pages.Support;
using Crawlstone.Tests.Features.ApiKeys.Support;

namespace Crawlstone.Tests.Features.ApiKeys.Pages;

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
        cut.Dialog().Split("Someone renamed it to Theirs in the meantime.").Should().HaveCount(2, "it says so once");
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

    [Theory]
    [InlineData("Rename")]
    [InlineData("Change limit")]
    public async Task Given_A_Change_Sent_Before_The_News_Was_Seen_It_Is_Refused_And_The_Next_One_Counts(string action)
    {
        // Arrange
        var issued = await IssueAsync();
        var cut = await RenderListAsync();
        await cut.ChooseAsync(action);
        await cut.TypeAsync(0, "88");
        var answer = JSInterop.SetupVoid("Date.now", _ => true);
        await Keys.RenameAsync(issued.Id, "77", Member, Ct);
        await Keys.ChangeLimitAsync(issued.Id, 77, Member, Ct);
        var theirs = await Keys.RotateAsync(issued.Id, TimeSpan.Zero, Member, Ct);
        await NewsAsync(cut, theirs);

        // Act
        await cut.SubmitAsync();
        var kept = await StoredAsync(issued.Id);
        await cut.InvokeAsync(() => answer.SetVoidResult());
        await cut.SubmitAsync();
        var changed = await StoredAsync(issued.Id);

        // Assert
        (kept.Name, kept.RequestsPerMinute).Should().Be(("77", 77));
        (changed.Name, changed.RequestsPerMinute).Should().Be(action is "Rename" ? ("88", 77) : ("77", 88));
    }

    [Fact]
    public async Task Given_A_Browser_That_Did_Not_Answer_It_Is_Asked_Again()
    {
        // Arrange
        var issued = await IssueAsync();
        var cut = await RenderListAsync();
        await cut.ChooseAsync("Revoke key");
        var lost = JSInterop.SetupVoid("Date.now", _ => true);
        var theirs = await Keys.RotateAsync(issued.Id, TimeSpan.Zero, Member, Ct);
        await NewsAsync(cut, theirs);
        await cut.InvokeAsync(() => lost.SetCanceled());
        JSInterop.SetupVoid("Date.now", _ => true).SetVoidResult();
        await cut.ConfirmAsync("Revoke key");

        // Act
        await cut.ConfirmAsync("Revoke key");

        // Assert
        (await StoredAsync(issued.Id)).RevokedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Given_A_New_Key_On_Screen_That_Somebody_Rotates_The_Dialog_Says_So()
    {
        // Arrange
        var issued = await IssueAsync();
        var cut = await RenderListAsync();
        await cut.ChooseAsync("Rotate key");
        await cut.SubmitAsync();
        await cut.WaitForStateAsync(() => cut.FindAll(".key-secret-value").Count == 1, Timeouts.Render);
        var before = cut.Dialog();

        // Act
        await NewsAsync(cut, await Keys.RotateAsync(issued.Id, TimeSpan.Zero, Member, Ct));

        // Assert
        before.Should().NotContain("rotated this key");
        cut.Dialog().Should().Contain("Someone rotated this key again in the meantime, so this one stops working.");
    }

    // The page has the news and has sent it, but the browser has not answered yet
    private async Task NewsAsync(IRenderedComponent<ApiKeysPage> cut, IssuedApiKey theirs)
    {
        Feed.Publish(new LiveUpdate("api-keys"));
        Fixture.Clock.Advance(TimeSpan.FromMilliseconds(200));
        await cut.WaitForStateAsync(() => cut.Table().Contains(theirs.Secret.LastFour), Timeouts.Render);
    }
}
