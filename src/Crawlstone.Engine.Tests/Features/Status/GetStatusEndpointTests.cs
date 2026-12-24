using Crawlstone.Engine.Features.Status;

namespace Crawlstone.Engine.Tests.Features.Status;

[Collection(nameof(AppTestCollection))]
public class GetStatusEndpointTests(AppFixture fixture) : TestBase(fixture)
{
    [Fact]
    public async Task Answers_Ok_With_The_Running_Version()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(GetStatusEndpoint.Route);
            scenario.StatusCodeShouldBeOk();
        });

        // Assert
        var status = await result.ReadAsJsonAsync<StatusResponse>();
        status.Should().Be(new StatusResponse("ok", new AppVersion().Value));
    }
}
