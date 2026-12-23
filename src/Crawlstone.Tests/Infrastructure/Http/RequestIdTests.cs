using Crawlstone.Components.Shell.Navigation;
using Crawlstone.Features.Status;
using Crawlstone.Infrastructure.Http;

namespace Crawlstone.Tests.Infrastructure.Http;

[Collection(nameof(AppTestCollection))]
public class RequestIdTests(AppFixture fixture) : TestBase(fixture)
{
    [Theory]
    [InlineData(GetStatusEndpoint.Route)]
    [InlineData(NavEntries.Home)]
    public async Task Given_Any_Request_The_Response_Names_Its_Id(string url)
    {
        // Act
        var result = await Host.Scenario(scenario => scenario.Get.Url(url));

        // Assert
        var requestId = result.Context.Response.Headers[RequestIds.Header].ToString();
        Guid.TryParse(requestId, out _).Should().BeTrue();
    }
}
