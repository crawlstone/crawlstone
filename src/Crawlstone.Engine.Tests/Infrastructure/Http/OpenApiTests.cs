using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Engine.Tests.Features.ApiKeys.Support;
using Crawlstone.Engine.Tests.Infrastructure.Http.Support;

namespace Crawlstone.Engine.Tests.Infrastructure.Http;

public class OpenApiTests(ApiKeysFixture fixture) : ApiKeysTestBase(fixture)
{
    [Fact]
    public async Task Describes_The_Native_Api_As_Reviewed()
    {
        // Arrange
        var key = await IssueAsync();

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(OpenApiRegistration.Route);
            scenario.WithBearer(key.Secret);
        });

        // Assert
        var document = await result.ReadAsTextAsync();
        await OpenApiSnapshot.VerifyAsync(document, Ct);
    }

    [Fact]
    public async Task Given_No_Key_It_Is_Closed()
    {
        // Act & Assert
        await Host.Scenario(scenario =>
        {
            scenario.Get.Url(OpenApiRegistration.Route);
            scenario.StatusCodeShouldBe(401);
        });
    }

    [Fact]
    public async Task Given_Another_Document_There_Is_None()
    {
        // Arrange
        var key = await IssueAsync();

        // Act & Assert
        await Host.Scenario(scenario =>
        {
            scenario.Get.Url("/openapi/v2.json");
            scenario.WithBearer(key.Secret);
            scenario.StatusCodeShouldBe(404);
        });
    }
}
