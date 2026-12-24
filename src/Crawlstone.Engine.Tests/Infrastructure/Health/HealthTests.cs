using Crawlstone.Engine.Infrastructure.Health;

namespace Crawlstone.Engine.Tests.Infrastructure.Health;

[Collection(nameof(AppTestCollection))]
public class HealthTests(AppFixture fixture) : TestBase(fixture)
{
    [Theory]
    [InlineData(HealthRoutes.Live)]
    [InlineData(HealthRoutes.Ready)]
    public async Task Given_A_Reachable_Database_The_Probe_Is_Healthy(string route)
    {
        // Act
        var result = await Host.Scenario(scenario => scenario.Get.Url(route));

        // Assert
        var body = await result.ReadAsTextAsync();
        body.Should().Be("Healthy");
    }
}
