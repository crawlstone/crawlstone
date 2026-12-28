using System.Text.Json.Nodes;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Jobs.Endpoints;
using Crawlstone.Engine.Jobs.Options;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Jobs.Support;

namespace Crawlstone.Engine.Tests.Jobs.Endpoints;

public class GetJobPagesEndpointTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    [Fact]
    public async Task Lists_The_Pages_Part_By_Part_In_The_Order_Sent()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var id = await StartAsync(NewSite(), 5, key);

        // Act
        var first = await GetAsync(id, "?limit=3", key);
        var second = await GetAsync(id, $"?limit=3&after={Body(first)["next"]!.GetValue<string>()}", key);

        // Assert
        PathsOf(first).Should().Equal("/1", "/2", "/3");
        PathsOf(second).Should().Equal("/4", "/5");
        Body(second)["next"].Should().BeNull();
        Items(first)[0]!["state"]!.GetValue<string>().Should().Be("completed");
        Items(first)[0]!["statusCode"]!.GetValue<int>().Should().Be(200);
        Items(first)[0]!["rung"]!.GetValue<string>().Should().Be("http");
        Items(first)[0]!["content"].Should().BeNull();
    }

    [Fact]
    public async Task Given_A_State_Only_Its_Pages_Are_Listed_With_Their_Error()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = NewSite();
        site.Answer = (request, _) =>
            request.Url.AbsolutePath is "/2"
                ? throw new CrawlstoneException(new CrawlstoneError(ErrorCode.RobotsDenied, "Not for robots."))
                : Task.FromResult(ScriptedSite.PageOf(request.Url));

        var id = await StartAsync(site, 3, key);

        // Act
        var result = await GetAsync(id, "?state=failed&include=content", key);

        // Assert
        PathsOf(result).Should().Equal("/2");
        Items(result)[0]!["error"]!.GetValue<string>().Should().Be("Not for robots.");
        Items(result)[0]!["errorCode"]!.GetValue<string>().Should().Be("robots_denied");
        Items(result)[0]!["content"].Should().BeNull();
    }

    [Fact]
    public async Task Given_Content_Is_Included_Each_Page_Has_What_Was_Scraped()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var id = await StartAsync(NewSite(), 2, key);

        // Act
        var result = await GetAsync(id, "?include=content", key);

        // Assert
        Items(result)
            .Select(page => page!["content"]!["markdown"]!.GetValue<string>())
            .Should().Equal("# /1", "# /2");
    }

    [Fact]
    public async Task Given_Large_Results_A_Part_Ends_Early_And_The_Next_One_Goes_On()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var large = new string('x', 6_000_000);
        var site = NewSite();
        site.Answer = (request, _) => Task.FromResult(ScriptedSite.PageOf(request.Url, markdown: large));
        var id = await StartAsync(site, 2, key);

        // Act
        var first = await GetAsync(id, "?include=content", key);
        var second = await GetAsync(id, $"?include=content&after={Body(first)["next"]!.GetValue<string>()}", key);

        // Assert
        PathsOf(first).Should().Equal("/1");
        PathsOf(second).Should().Equal("/2");
        Body(second)["next"].Should().BeNull();
    }

    [Fact]
    public async Task Given_An_Expired_Job_The_Answer_Says_So()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var id = await StartAsync(NewSite(), 1, key);
        Fixture.Clock.Advance(TimeSpan.FromHours(new JobsOptions().RetentionHours));

        // Act
        var result = await GetAsync(id, "", key, 404);
        var job = await Reader.GetAsync(id, Member, Ct);

        // Assert
        Body(result)["detail"]!.GetValue<string>().Should().Contain("expired");
        job.Completed.Should().Be(1);
    }

    [Theory]
    [InlineData("?limit=201")]
    [InlineData("?limit=ten")]
    [InlineData("?after=nonsense")]
    [InlineData("?state=broken")]
    [InlineData("?include=everything")]
    public async Task Given_A_Broken_Query_It_Is_Refused(string query)
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var id = await StartAsync(NewSite(), 1, key);

        // Act
        var result = await GetAsync(id, query, key, 400);

        // Assert
        Body(result)["code"]!.GetValue<string>().Should().Be("invalid_request");
    }

    [Theory]
    [InlineData("?limit=ten", "limit")]
    [InlineData("?state=foo", "state")]
    public async Task Given_A_Value_That_Cannot_Be_Read_The_Problem_Names_Its_Parameter(string query, string parameter)
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var id = await StartAsync(NewSite(), 1, key);

        // Act
        var result = await GetAsync(id, query, key, 400);

        // Assert
        Body(result)["detail"]!.GetValue<string>().Should().Be($"The value of `{parameter}` can't be read.");
    }

    private async Task<Guid> StartAsync(ScriptedSite site, int pages, IssuedApiKey key)
    {
        var job = await Starter.StartBatchAsync(Batch(site.Urls(pages)), CallerOf(key), key: null, Ct);
        await WaitForEndAsync(job.Id);

        return job.Id;
    }

    private Task<IScenarioResult> GetAsync(Guid id, string query, IssuedApiKey key, int status = 200) =>
        Host.Scenario(scenario =>
        {
            scenario.Get.Url($"{GetJobEndpoint.UrlOf(id)}/pages{query}");
            scenario.WithBearer(key.Secret);
            scenario.StatusCodeShouldBe(status);
        });

    private static JsonArray Items(IScenarioResult result) => Body(result)["items"]!.AsArray();

    private static List<string> PathsOf(IScenarioResult result) =>
        [.. Items(result).Select(page => new Uri(page!["url"]!.GetValue<string>()).AbsolutePath)];
}
