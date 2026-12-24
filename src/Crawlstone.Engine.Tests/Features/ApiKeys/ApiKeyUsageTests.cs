using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Tests.Features.ApiKeys.Support;

namespace Crawlstone.Engine.Tests.Features.ApiKeys;

public class ApiKeyUsageTests(ApiKeysFixture fixture) : ApiKeysTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Used_Key_The_List_Tells_Its_Use_After_The_Next_Write()
    {
        // Arrange
        var issued = await IssueAsync();
        await StatusOfAsync(issued.Secret);
        await StatusOfAsync(issued.Secret);

        // Act
        await WaitForWriteAsync(issued.Id);
        var keys = await Keys.ListAsync(Ct);

        // Assert
        var overview = keys.Single(key => key.Key.Id == issued.Id);
        overview.Requests.Should().Be(2);
        overview.LastUsedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Given_Two_Instances_That_Stop_The_Uses_Of_Both_Add_Up()
    {
        // Arrange
        var issued = await IssueAsync();
        var first = await StartInstanceAsync();
        var second = await StartInstanceAsync();
        await StatusOfAsync(first, issued.Secret);
        await StatusOfAsync(second, issued.Secret);

        // Act
        await Task.WhenAll(first.StopAsync(Ct), second.StopAsync(Ct));
        var usage = await LoadAsync<ApiKeyUsage>(issued.Id);

        // Assert
        usage!.Requests.Should().Be(2);

        await first.DisposeAsync();
        await second.DisposeAsync();
    }

    [Fact]
    public async Task Given_A_Refused_Key_Nothing_Is_Counted()
    {
        // Arrange
        var revoked = await IssueAsync();
        await Keys.RevokeAsync(revoked.Id, Member, Ct);
        await StatusOfAsync(revoked.Secret);

        var used = await IssueAsync();
        await StatusOfAsync(used.Secret);

        // Act
        await WaitForWriteAsync(used.Id);
        var usage = await LoadAsync<ApiKeyUsage>(revoked.Id);

        // Assert
        usage.Should().BeNull();
    }

    // The clock moves in every round, since the writer may not have started its wait at the first one
    private async Task WaitForWriteAsync(Guid keyId)
    {
        using var patience = new CancellationTokenSource(Timeouts.Projection, TimeProvider.System);

        while (await LoadAsync<ApiKeyUsage>(keyId) is null)
        {
            patience.Token.ThrowIfCancellationRequested();
            Fixture.Clock.Advance(ApiKeyUsageWriter.Interval);
        }
    }
}
