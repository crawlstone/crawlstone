using System.Text.Json.Nodes;
using Crawlstone.Engine.Features.Compat;
using Crawlstone.Engine.Tests.Features.Compat.Support;
using Crawlstone.Engine.Tests.Features.Jobs.Support;

namespace Crawlstone.Engine.Tests.Features.Compat.Jobs;

public class OpenCompatJobsTests(JobsFixture fixture) : CompatJobsTestBase(fixture)
{
    [Fact]
    public async Task Lists_The_Crawls_Of_The_Key_That_Run_Without_Their_Secrets()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var other = await IssueKeyAsync(Job.OtherKeyName);
        var site = HeldSite();
        var body = new
        {
            url = site.Url("/docs"),
            limit = 7,
            delay = 0.5,
            sitemap = "skip",
            scrapeOptions = new { headers = new { Authorization = Job.Secret } }
        };
        var id = await StartedAsync(Crawls, body, key);
        await StartedAsync(Batches, new { urls = site.Urls(1) }, key);
        await StartedAsync(Crawls, body, other);

        // Act
        var result = await GetAsync(GetActiveCrawlsEndpoint.Route, key);
        var crawl = Body(result)["crawls"]!.AsArray().Single()!;

        // Assert
        MembersOf(result).Should().BeEquivalentTo("success", "crawls");
        crawl["id"]!.GetValue<Guid>().Should().Be(id);
        crawl["teamId"]!.GetValue<Guid>().Should().Be(key.Id);
        crawl["url"]!.GetValue<string>().Should().Be(site.Url("/docs"));
        crawl["options"]!["limit"]!.GetValue<int>().Should().Be(7);
        crawl["options"]!["delay"]!.GetValue<double>().Should().Be(0.5);
        crawl["options"]!["scrapeOptions"]!["formats"].Should().NotBeNull();
        result.ReadAsText().Should().NotContain(Job.Secret);
    }

    [Fact]
    public async Task Counts_The_Open_Pages_Of_The_Key_Alone()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var other = await IssueKeyAsync(Job.OtherKeyName);
        var site = HeldSite();
        await StartedAsync(Batches, new { urls = site.Urls(5), maxConcurrency = 2 }, key);
        await StartedAsync(Batches, new { urls = site.Urls(4) }, other);
        const string expected =
            """
            {
              "success": true, "jobsInQueue": 5, "activeJobsInQueue": 2, "waitingJobsInQueue": 3, "maxConcurrency": 16
            }
            """;

        // Act
        var result = await GetAsync(GetQueueStatusEndpoint.Route, key);

        // Assert
        JsonNode.DeepEquals(Body(result), JsonNode.Parse(expected)).Should().BeTrue(result.ReadAsText());
    }
}
