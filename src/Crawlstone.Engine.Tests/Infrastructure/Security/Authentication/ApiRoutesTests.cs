using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Microsoft.AspNetCore.Http;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Authentication;

public class ApiRoutesTests : UnitTestBase
{
    // PageRequests has the same prefixes: a path only one of them knew would lose its error body or its key
    [Theory]
    [InlineData("/api/v1/me", true)]
    [InlineData("/API/v1/me", true)]
    [InlineData("/v2/scrape", true)]
    [InlineData("/v1/scrape", true)]
    [InlineData("/v0", true)]
    [InlineData("/files/token", true)]
    [InlineData("/openapi/v1.json", true)]
    [InlineData("/", false)]
    [InlineData("/keys", false)]
    [InlineData("/apikeys", false)]
    [InlineData("/v1x", false)]
    [InlineData("/v2x", false)]
    public void Given_A_Get_It_Is_For_The_Api_Or_For_A_Page(string path, bool isApi)
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        context.Request.Method = HttpMethods.Get;

        // Act
        var (api, page) = (ApiRoutes.IsApi(context.Request), PageRequests.IsPage(context.Request));

        // Assert
        api.Should().Be(isApi);
        page.Should().Be(!isApi);
    }
}
