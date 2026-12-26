using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Endpoints;
using Crawlstone.Engine.Tests.ApiKeys.Support;

namespace Crawlstone.Engine.Tests.ApiKeys.Endpoints;

public class GetMeEndpointTests(ApiKeysFixture fixture) : ApiKeysTestBase(fixture)
{
    [Fact]
    public async Task Answers_The_Calling_Key_With_Its_Limits_And_Use()
    {
        // Arrange
        var issued = await IssueAsync(IssueApiKey() with { RequestsPerMinute = Key.Limit });

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(GetMeEndpoint.Route);
            scenario.WithBearer(issued.Secret);
        });

        // Assert
        var me = await JsonOfAsync(result);
        me.GetProperty("name").GetString().Should().Be(Key.Name.Default);
        me.GetProperty("lastFour").GetString().Should().Be(issued.Secret.LastFour);
        me.TryGetProperty("expiresAt", out _).Should().BeFalse();
        me.GetProperty("requests").GetProperty("perMinute").GetInt32().Should().Be(Key.Limit.Default);
        me.GetProperty("requests").GetProperty("used").GetInt32().Should().Be(1);
        me.GetProperty("requests").GetProperty("remaining").GetInt32().Should().Be(Key.Limit.Default - 1);
        me.GetProperty("statusRequests").GetProperty("perMinute").GetInt32().Should().Be(1_500);
    }

    [Fact]
    public async Task Given_The_Key_In_X_Api_Key_It_Answers()
    {
        // Arrange
        var issued = await IssueAsync();

        // Act & Assert
        await Host.Scenario(scenario =>
        {
            scenario.Get.Url(GetMeEndpoint.Route);
            scenario.WithKeyHeader(issued.Secret);
            scenario.StatusCodeShouldBe(200);
        });
    }

    [Fact]
    public async Task Given_The_Old_Secret_Of_A_Rotation_It_Names_That_Ones_End()
    {
        // Arrange
        var issued = await IssueAsync();
        var rotated = await Keys.RotateAsync(issued.Id, ApiKeyAdministration.DefaultGrace, Member, Ct);

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(GetMeEndpoint.Route);
            scenario.WithBearer(issued.Secret);
        });

        // Assert
        var me = await JsonOfAsync(result);
        me.GetProperty("lastFour").GetString().Should().Be(issued.Secret.LastFour);
        me.GetProperty("expiresAt").GetDateTimeOffset().Should().Be(rotated.OldExpiresAt!.Value);
    }
}
