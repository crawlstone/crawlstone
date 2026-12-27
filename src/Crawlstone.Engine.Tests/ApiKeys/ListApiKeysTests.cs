using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Tests.ApiKeys.Support;

namespace Crawlstone.Engine.Tests.ApiKeys;

public class ListApiKeysTests(ApiKeysFixture fixture) : ApiKeysTestBase(fixture)
{
    private Task<IssuedApiKey> IssueNamedAsync(string name) => IssueAsync(new IssueApiKey(name));

    [Fact]
    public async Task Given_Two_Of_Three_Keys_Only_They_Are_Listed_The_Newest_First_With_Their_Use()
    {
        // Arrange
        var first = await IssueNamedAsync(Key.Name);
        MomentPasses();
        await IssueNamedAsync($"{Key.Name.Default} other");
        MomentPasses();
        var second = await IssueNamedAsync(Key.Name.Updated);
        await StatusOfAsync(first.Secret);
        await WaitForWriteAsync(first.Id);

        // Act
        var keys = await Keys.ListAsync([first.Id, second.Id], Ct);

        // Assert
        keys.Select(overview => overview.Key.Id).Should().Equal(second.Id, first.Id);
        keys[1].Requests.Should().Be(1);
        keys[1].LastUsedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Given_An_Empty_Set_Of_Keys_No_Key_Is_Listed()
    {
        // Arrange
        await IssueAsync();

        // Act
        var keys = await Keys.ListAsync([], Ct);

        // Assert
        keys.Should().BeEmpty();
    }
}
