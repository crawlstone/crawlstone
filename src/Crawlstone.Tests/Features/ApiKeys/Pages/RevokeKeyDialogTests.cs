using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Tests.Features.ApiKeys.Pages.Support;

namespace Crawlstone.Tests.Features.ApiKeys.Pages;

public class RevokeKeyDialogTests(ApiKeysPageFixture fixture) : ApiKeysPageTestBase(fixture)
{
    [Fact]
    public async Task Names_The_Effect_And_The_Last_Use()
    {
        // Arrange
        await IssueAsync();
        var cut = await RenderListAsync();

        // Act
        await cut.ChooseAsync("Revoke key");

        // Assert
        cut.Dialog().Should().Contain("Requests with this key are refused from then on.");
        cut.Dialog().Should().Contain("It has never been used.");
        cut.Dialog().Should().NotContain("Jobs it started");
    }

    [Fact]
    public async Task Given_A_Used_Key_It_Says_What_Happens_To_Its_Jobs()
    {
        // Arrange
        var issued = await IssueAsync();
        await using (var session = Store.LightweightSession())
        {
            session.Store(new ApiKeyUsage(issued.Id, Fixture.Clock.GetUtcNow(), 1));
            await session.SaveChangesAsync(Ct);
        }

        var cut = await RenderListAsync();

        // Act
        await cut.ChooseAsync("Revoke key");

        // Assert
        cut.Dialog().Should().Contain("Jobs it started keep running.");
    }

    [Fact]
    public async Task Revokes_The_Key_Once_Confirmed()
    {
        // Arrange
        var issued = await IssueAsync();
        var cut = await RenderListAsync();
        await cut.ChooseAsync("Revoke key");

        // Act
        var button = cut.FindAll("dialog button").Single(button => button.TextContent.Trim() == "Revoke key");
        await button.ClickAsync(new());
        await cut.WaitForStateAsync(() => cut.Table().Contains("Revoked"), Timeouts.Render);
        var stored = await StoredAsync(issued.Id);

        // Assert
        stored.RevokedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Given_Cancel_The_Key_Stays()
    {
        // Arrange
        var issued = await IssueAsync();
        var cut = await RenderListAsync();
        await cut.ChooseAsync("Revoke key");

        // Act
        await cut.ClickAsync("Cancel");
        await cut.CloseDialogAsync();
        var stored = await StoredAsync(issued.Id);

        // Assert
        stored.RevokedAt.Should().BeNull();
        cut.FindAll("dialog").Should().BeEmpty();
    }
}
