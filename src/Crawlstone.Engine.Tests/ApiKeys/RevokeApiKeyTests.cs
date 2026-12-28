using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Projections;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.ApiKeys.Support;

namespace Crawlstone.Engine.Tests.ApiKeys;

public class RevokeApiKeyTests(ApiKeysFixture fixture) : ApiKeysTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Key_In_Use_On_Two_Instances_Both_Refuse_The_Next_Request()
    {
        // Arrange
        var issued = await IssueAsync();
        var before = await StatusOfAsync(Other, issued.Secret);

        // Act
        await Keys.RevokeAsync(issued.Id, Member, Ct);
        var here = await StatusOfAsync(Host, issued.Secret);
        var there = await StatusOfAsync(Other, issued.Secret);

        // Assert
        before.Should().Be(200);
        here.Should().Be(401);
        there.Should().Be(401);
    }

    [Fact]
    public async Task Given_A_Rotation_Under_Way_Both_Secrets_Stop()
    {
        // Arrange
        var issued = await IssueAsync();
        var rotated = await Keys.RotateAsync(issued.Id, ApiKeyAdministration.DefaultGrace, Member, Ct);

        // Act
        await Keys.RevokeAsync(issued.Id, Member, Ct);
        var previous = await StatusOfAsync(issued.Secret);
        var current = await StatusOfAsync(rotated.Secret);

        // Assert
        previous.Should().Be(401);
        current.Should().Be(401);
    }

    [Fact]
    public async Task Given_A_Revoked_Key_Revoking_It_Again_Changes_Nothing()
    {
        // Arrange
        var issued = await IssueAsync();
        await Keys.RevokeAsync(issued.Id, Member, Ct);

        // Act
        await Keys.RevokeAsync(issued.Id, Member, Ct);
        var stream = await FetchStreamAsync(issued.Id);

        // Assert
        stream.Should().HaveCount(2);
    }

    [Fact]
    public async Task Given_A_Rotation_At_The_Same_Moment_One_Is_Refused_And_A_Revoke_That_Saw_It_Ends_Both_Secrets()
    {
        // Arrange
        var issued = await IssueAsync();
        var seen = (await Keys.ListAsync(Ct)).Single(overview => overview.Key.Id == issued.Id).Key;
        IssuedApiKey? rotated = null;

        // Act
        var refusals = await Task.WhenAll(
            Record.ExceptionAsync(() => Keys.RevokeAsync(seen, Member, Ct)).AsTask(),
            Record.ExceptionAsync(RotateAsync).AsTask());
        await Keys.RevokeAsync(issued.Id, Member, Ct);
        var old = await StatusOfAsync(issued.Secret);
        var current = rotated is null ? 401 : await StatusOfAsync(rotated.Secret);

        // Assert
        refusals.OfType<CrawlstoneException>().Should().ContainSingle();
        old.Should().Be(401);
        current.Should().Be(401);

        async Task RotateAsync() =>
            rotated = await OtherKeys.RotateAsync(seen, ApiKeyAdministration.DefaultGrace, Member, Ct);
    }

    [Fact]
    public async Task Given_A_Revoked_Key_It_Says_When_It_Was_Revoked()
    {
        // Arrange
        var issued = await IssueAsync();
        await Keys.RevokeAsync(issued.Id, Member, Ct);

        // Act
        var key = await LoadAsync<ApiKey>(issued.Id);
        var stream = await FetchStreamAsync(issued.Id);

        // Assert
        key!.RevokedAt.Should().BeCloseTo(stream[1].Timestamp, TimeSpan.FromSeconds(1));
    }
}
