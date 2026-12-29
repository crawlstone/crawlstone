using System.Text.Json.Nodes;
using Crawlstone.Engine.Firecrawl.Endpoints;
using Crawlstone.Engine.Tests.Firecrawl.Support;
using Crawlstone.Engine.Tests.Infrastructure.Errors.Support;
using Crawlstone.Engine.Tests.Scrape.Support;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Firecrawl.Endpoints;

public class AccountEndpointTests(ScrapingFixture fixture) : CompatTestBase(fixture)
{
    private const string Credits =
        """
        {
          "success": true,
          "data": {
            "remainingCredits": 1000000000, "planCredits": 1000000000,
            "billingPeriodStart": null, "billingPeriodEnd": null
          },
          "remaining_credits": 1000000000,
          "total_credits_used": 0
        }
        """;

    private const string Tokens =
        """
        {
          "success": true,
          "data": {
            "remainingTokens": 1000000000, "planTokens": 1000000000,
            "billingPeriodStart": null, "billingPeriodEnd": null
          }
        }
        """;

    private const string NoPeriods =
        """
        { "success": true, "periods": [] }
        """;

    private const string Queue =
        """
        {
          "success": true, "jobsInQueue": 0, "activeJobsInQueue": 0, "waitingJobsInQueue": 0, "maxConcurrency": 16
        }
        """;

    private const string Idle =
        """
        { "success": true, "current": 0, "max": 16, "concurrency": 0, "maxConcurrency": 16 }
        """;

    private const string OneRuns =
        """
        { "success": true, "current": 1, "max": 16, "concurrency": 1, "maxConcurrency": 16 }
        """;

    [Theory]
    [InlineData(GetCreditUsageEndpoint.Route, Credits)]
    [InlineData(GetTokenUsageEndpoint.Route, Tokens)]
    [InlineData(GetCreditHistoryEndpoint.Route, NoPeriods)]
    [InlineData(GetTokenHistoryEndpoint.Route, NoPeriods)]
    [InlineData(GetQueueStatusEndpoint.Route, Queue)]
    [InlineData(GetConcurrencyEndpoint.Route, Idle)]
    public async Task Answers_What_Firecrawls_Clients_Read(string url, string expected)
    {
        // Act
        var result = await GetAsync(url);

        // Assert
        JsonNode.DeepEquals(Body(result), JsonNode.Parse(expected)).Should().BeTrue(result.ReadAsText());
    }

    [Fact]
    public async Task Given_A_Scrape_That_Runs_It_Counts_Until_It_Ends()
    {
        // Arrange
        var arrived = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var page = SiteAnswers.Held(gate.Task, SiteAnswers.Html(Scraping.Page));
        var site = Fixture.Site.NewHost().Answer("/", context =>
        {
            arrived.TrySetResult();
            return page(context);
        });

        // Act
        var scrape = PostAsync($$"""{ "url": "{{site.Url("/")}}" }""", 200);
        await arrived.Task.WaitAsync(Ct);
        var during = await GetAsync(GetConcurrencyEndpoint.Route);

        gate.SetResult();
        await scrape;
        var after = await GetAsync(GetConcurrencyEndpoint.Route);

        // Assert
        JsonNode.DeepEquals(Body(during), JsonNode.Parse(OneRuns)).Should().BeTrue(during.ReadAsText());
        JsonNode.DeepEquals(Body(after), JsonNode.Parse(Idle)).Should().BeTrue(after.ReadAsText());
    }

    [Theory]
    [InlineData(GetCreditUsageEndpoint.Route)]
    [InlineData(GetTokenUsageEndpoint.Route)]
    [InlineData(GetCreditHistoryEndpoint.Route)]
    [InlineData(GetTokenHistoryEndpoint.Route)]
    [InlineData(GetTeamActivityEndpoint.Route)]
    [InlineData(GetQueueStatusEndpoint.Route)]
    [InlineData(GetConcurrencyEndpoint.Route)]
    public async Task Given_No_Key_The_Answer_Is_401(string url)
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(url);
            scenario.StatusCodeShouldBe(401);
        });

        // Assert
        result.Assert.CompatError("UNAUTHORIZED");
    }
}
