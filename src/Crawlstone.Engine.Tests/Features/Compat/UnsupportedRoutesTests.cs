using Crawlstone.Engine.Features.Compat;
using Crawlstone.Engine.Tests.Features.ApiKeys.Support;
using Crawlstone.Engine.Tests.Features.Compat.Support;
using Crawlstone.Engine.Tests.Features.Scraping.Support;
using Crawlstone.Engine.Tests.Infrastructure.Errors.Support;
using Microsoft.AspNetCore.Http;

namespace Crawlstone.Engine.Tests.Features.Compat;

public class UnsupportedRoutesTests(ScrapingFixture fixture) : CompatTestBase(fixture)
{
    [Theory]
    [InlineData("POST", "/v2/crawl/params-preview")]
    [InlineData("POST", "/v2/extract")]
    [InlineData("POST", "/v2/parse")]
    [InlineData("GET", "/v2/scrape/0197f0a0-0000-7000-8000-000000000000")]
    [InlineData("PATCH", "/v2/monitor/1")]
    [InlineData("GET", "/v2/test/status/none")]
    [InlineData("GET", "/V2/nothing")]
    [InlineData("GET", "/v2")]
    public async Task Given_A_Route_Crawlstone_Does_Not_Have_The_Answer_Says_So(string method, string url)
    {
        // Act
        var result = await SendAsync(method, url, StatusCodes.Status404NotFound);

        // Assert
        var sentence = result.Assert.CompatError("NOT_FOUND");
        sentence.Should().Be("Crawlstone does not support this endpoint");
    }

    [Theory]
    [InlineData("GET", PostCompatScrapeEndpoint.Route)]
    [InlineData("DELETE", PostCompatScrapeEndpoint.Route)]
    [InlineData("POST", GetConcurrencyEndpoint.Route)]
    [InlineData("POST", "/V2/Team/credit-usage/")]
    [InlineData("GET", "/v2/crawl")]
    [InlineData("POST", "/v2/crawl/active")]
    [InlineData("PUT", "/v2/batch/scrape/0197f0a0-0000-7000-8000-000000000000")]
    public async Task Given_A_Method_The_Route_Does_Not_Take_The_Answer_Is_405(string method, string url)
    {
        // Act
        var result = await SendAsync(method, url, StatusCodes.Status405MethodNotAllowed);

        // Assert
        result.Assert.CompatError("METHOD_NOT_ALLOWED");
    }

    [Fact]
    public async Task Given_No_Key_The_Answer_Does_Not_Tell_What_Exists()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Post.Url("/v2/nothing");
            scenario.StatusCodeShouldBe(401);
        });

        // Assert
        result.Assert.CompatError("UNAUTHORIZED");
    }

    private async Task<IScenarioResult> SendAsync(string method, string url, int status)
    {
        var key = await IssueKeyAsync();

        return await Host.Scenario(scenario =>
        {
            scenario.Get.Url(url);
            scenario.ConfigureHttpContext(context => context.Request.Method = method);
            scenario.WithBearer(key.Secret);
            scenario.StatusCodeShouldBe(status);
        });
    }
}
