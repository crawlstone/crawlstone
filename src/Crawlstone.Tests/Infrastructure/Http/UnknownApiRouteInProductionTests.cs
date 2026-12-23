using Crawlstone.Tests.Infrastructure.Authentication.Support;

namespace Crawlstone.Tests.Infrastructure.Http;

// Development's fake admin would hide a catch-all that is open to anybody
[Collection(nameof(ProductionTestCollection))]
public class UnknownApiRouteInProductionTests(ProductionFixture fixture) : TestBase(fixture)
{
    [Theory]
    [InlineData("/api/v1/nothing")]
    [InlineData("/api/v1/scrape/nothing")]
    public async Task Given_No_Key_A_Post_To_An_Unknown_Route_Is_401(string url)
    {
        // Act & Assert
        await Host.Scenario(scenario =>
        {
            scenario.Post.Url(url);
            scenario.StatusCodeShouldBe(401);
        });
    }
}
