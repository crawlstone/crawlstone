using Crawlstone.Engine.Firecrawl.Endpoints;
using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Firecrawl.Support;
using Crawlstone.Engine.Tests.Scrape.Support;
using Microsoft.AspNetCore.Http;

namespace Crawlstone.Engine.Tests.Infrastructure.Http;

public class CompatClientsTests(ScrapingFixture fixture) : CompatTestBase(fixture)
{
    private const string Website = "https://app.example";

    [Fact]
    public async Task Given_A_Browser_That_Asks_First_It_May_Call_Without_A_Key()
    {
        // Act
        var result = await AskFirstAsync(PostCompatScrapeEndpoint.Route, StatusCodes.Status204NoContent);

        // Assert
        var headers = result.Context.Response.Headers;
        headers.AccessControlAllowOrigin.ToString().Should().Be("*");
        headers.AccessControlAllowMethods.ToString().Should().Be("POST");
        headers.AccessControlAllowHeaders.ToString().Should().Be("authorization,content-type");
        headers.AccessControlAllowCredentials.Should().BeEmpty();
    }

    [Theory]
    [InlineData("/api/v1/scrape")]
    [InlineData("/v1/scrape")]
    [InlineData("/files/token")]
    public async Task Given_Any_Other_Address_A_Browser_May_Not_Call_It(string url)
    {
        // Act
        var result = await AskFirstAsync(url, status: null);

        // Assert
        result.Context.Response.Headers.AccessControlAllowOrigin.Should().BeEmpty();
    }

    [Theory]
    [InlineData(false, 401)]
    [InlineData(true, 200)]
    public async Task Given_A_Website_It_Can_Read_The_Answer_And_The_Refusal(bool hasKey, int status)
    {
        // Arrange
        var key = await IssueKeyAsync();

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(GetCreditUsageEndpoint.Route);
            scenario.WithRequestHeader("Origin", Website);
            if (hasKey) scenario.WithBearer(key.Secret);
            scenario.StatusCodeShouldBe(status);
        });

        // Assert
        var headers = result.Context.Response.Headers;
        headers.AccessControlAllowOrigin.ToString().Should().Be("*");
        headers.AccessControlExposeHeaders.ToString().Should().Be($"Retry-After,{RequestIds.Header}");
    }

    [Theory]
    [InlineData(GetCreditUsageEndpoint.Route, 200)]
    [InlineData(PostCompatScrapeEndpoint.Route, 405)]
    public async Task Given_A_Head_It_Is_Answered_As_A_Get_Without_A_Body(string url, int status)
    {
        // Arrange
        var key = await IssueKeyAsync();

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Head.Url(url);
            scenario.WithBearer(key.Secret);
            scenario.StatusCodeShouldBe(status);
        });

        // Assert
        result.ReadAsText().Should().BeEmpty();
    }

    private Task<IScenarioResult> AskFirstAsync(string url, int? status) =>
        Host.Scenario(scenario =>
        {
            scenario.Get.Url(url);
            scenario.ConfigureHttpContext(context => context.Request.Method = HttpMethods.Options);
            scenario.WithRequestHeader("Origin", Website);
            scenario.WithRequestHeader("Access-Control-Request-Method", "POST");
            scenario.WithRequestHeader("Access-Control-Request-Headers", "authorization,content-type");
            if (status is { } expected) scenario.StatusCodeShouldBe(expected);
            else scenario.IgnoreStatusCode();
        });
}
