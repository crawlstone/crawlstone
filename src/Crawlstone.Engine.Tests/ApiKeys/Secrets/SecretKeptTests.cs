using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Projections;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.ApiKeys.Secrets;

public class SecretKeptTests(ApiKeysFixture fixture) : ApiKeysTestBase(fixture)
{
    private ApiKeyAdministration FailingAt(bool afterCommit)
    {
        var store = Host.Services.GetRequiredService<IDocumentStore>();
        var storage = ActivatorUtilities.CreateInstance<ApiKeyStorage>(
            Host.Services, FailingStore.Of(store, afterCommit));

        return ActivatorUtilities.CreateInstance<ApiKeyAdministration>(Host.Services, storage);
    }

    [Fact]
    public async Task Given_A_Failure_After_The_Key_Was_Saved_Its_Secret_Is_Answered()
    {
        // Act
        var issued = await FailingAt(afterCommit: true).IssueAsync(IssueApiKey(), Member, Ct);

        // Assert
        (await StatusOfAsync(issued.Secret)).Should().Be(200);
    }

    [Fact]
    public async Task Given_A_Failure_After_The_Rotation_Was_Saved_The_New_Secret_Is_Answered()
    {
        // Arrange
        var issued = await IssueAsync();

        // Act
        var rotated = await FailingAt(afterCommit: true).RotateAsync(issued.Id, TimeSpan.Zero, Member, Ct);

        // Assert
        (await StatusOfAsync(rotated.Secret)).Should().Be(200);
        (await StatusOfAsync(issued.Secret)).Should().Be(401);
    }

    [Fact]
    public async Task Given_A_Failure_Before_The_Rotation_Was_Saved_It_Fails_And_The_Old_Secret_Works()
    {
        // Arrange
        var issued = await IssueAsync();

        // Act
        var rotation = () => FailingAt(afterCommit: false).RotateAsync(issued.Id, TimeSpan.Zero, Member, Ct);

        // Assert
        await rotation.Should().ThrowAsync<IOException>();
        (await StatusOfAsync(issued.Secret)).Should().Be(200);
    }
}
