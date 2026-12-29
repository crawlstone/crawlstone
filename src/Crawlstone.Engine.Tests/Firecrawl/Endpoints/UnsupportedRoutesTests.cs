using Crawlstone.Engine.Firecrawl.Endpoints;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Firecrawl.Support;
using Crawlstone.Engine.Tests.Infrastructure.Errors.Support;
using Crawlstone.Engine.Tests.Scrape.Support;
using Microsoft.AspNetCore.Http;

namespace Crawlstone.Engine.Tests.Firecrawl.Endpoints;

public class UnsupportedRoutesTests(ScrapingFixture fixture) : CompatTestBase(fixture)
{
    [Theory]
    [InlineData("POST", "/v2/parse")]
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
    [InlineData("POST", "/v2/agent", "`/v2/search`")]
    [InlineData("DELETE", "/v2/agent/0197f0a0-0000-7000-8000-000000000000", "`/v2/search`")]
    [InlineData("POST", "/v2/scrape/0197f0a0-0000-7000-8000-000000000000/interact", "`actions`")]
    [InlineData("POST", "/v2/browser", "`actions`")]
    [InlineData("GET", "/v2/scrape/0197f0a0-0000-7000-8000-000000000000", "does not keep")]
    [InlineData("POST", "/v2/crawl/params-preview", "`/v2/crawl`")]
    [InlineData("PATCH", "/v2/monitor/1", "schedule")]
    [InlineData("GET", "/v2/search/research/papers/1", "`research`")]
    [InlineData("GET", "/v2/team/web-bot-auth", "cloud")]
    public async Task Given_A_Feature_Crawlstone_Does_Not_Have_The_Answer_Says_What_To_Use(
        string method, string url, string hint)
    {
        // Act
        var result = await SendAsync(method, url, StatusCodes.Status404NotFound);

        // Assert
        var sentence = result.Assert.CompatError("NOT_FOUND");
        sentence.Should().Contain(hint);
    }

    [Theory]
    [InlineData("POST", "/v2/extract")]
    [InlineData("GET", "/v2/extract/0197f0a0-0000-7000-8000-000000000000")]
    public async Task Given_What_Firecrawl_Shut_Down_The_Answer_Is_410(string method, string url)
    {
        // Act
        var result = await SendAsync(method, url, StatusCodes.Status410Gone);

        // Assert
        var sentence = result.Assert.CompatError("GONE");
        sentence.Should().Contain("`/v2/scrape`");
    }

    [Theory]
    [InlineData("POST", "/v1/scrape")]
    [InlineData("GET", "/v1/crawl/nope")]
    [InlineData("GET", "/v1")]
    [InlineData("POST", "/v0/scrape")]
    public async Task Given_An_Older_Version_Of_Firecrawl_The_Answer_Is_410_Without_A_Key(string method, string url)
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(url);
            scenario.ConfigureHttpContext(context => context.Request.Method = method);
            scenario.StatusCodeShouldBe(StatusCodes.Status410Gone);
        });

        // Assert
        var sentence = result.Assert.CompatError("GONE");
        sentence.Should().Contain("`/v2`");
    }

    [Theory]
    [InlineData("GET", "/v2/crawl/nope")]
    [InlineData("DELETE", "/v2/crawl/nope")]
    [InlineData("GET", "/v2/batch/scrape/nope/errors")]
    public async Task Given_A_Word_In_The_Place_Of_An_Id_The_Answer_Speaks_Of_The_Job(string method, string url)
    {
        // Act
        var result = await SendAsync(method, url, StatusCodes.Status404NotFound);

        // Assert
        var sentence = result.Assert.CompatError("NOT_FOUND");
        sentence.Should().Be("There is no such job.");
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
