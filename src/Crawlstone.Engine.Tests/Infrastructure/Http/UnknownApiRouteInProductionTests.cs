
namespace Crawlstone.Engine.Tests.Infrastructure.Http;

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

    [Fact]
    public async Task Given_Nobody_Signed_In_An_Unknown_Api_Route_Answers_401_As_Problem_Json()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url("/api/v1/no-such-route");
            scenario.StatusCodeShouldBe(401);
        });

        // Assert
        result.Context.Response.ContentType.Should().StartWith("application/problem+json");
    }
}
