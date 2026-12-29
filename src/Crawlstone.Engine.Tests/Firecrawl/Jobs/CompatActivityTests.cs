using System.Text.Json.Nodes;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Firecrawl.Endpoints;
using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Tests.Activity.Support;
using Crawlstone.Engine.Tests.Firecrawl.Support;
using Crawlstone.Engine.Tests.Infrastructure.Errors.Support;
using Crawlstone.Engine.Tests.Jobs.Support;
using Marten;

namespace Crawlstone.Engine.Tests.Firecrawl.Jobs;

public class CompatActivityTests(JobsFixture fixture) : CompatJobsTestBase(fixture)
{
    private const string Route = GetTeamActivityEndpoint.Route;

    [Fact]
    public async Task Given_Requests_And_A_Job_They_Are_One_List_Over_Its_Parts()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var crawl = await EndedAsync(Crawls, new { url = NewSite().Url("/docs"), sitemap = "skip" }, key);
        var scrape = RecordOf(key, RequestKind.Scrape, hoursAgo: 1);
        var parse = RecordOf(key, RequestKind.Parse, hoursAgo: 2);
        await StoreAsync(
            scrape,
            parse,
            RecordOf(key, RequestKind.Crawl, hoursAgo: 1),
            RecordOf(key, RequestKind.JobPage, hoursAgo: 1),
            RecordOf(key, RequestKind.Map, hoursAgo: 25));

        // Act
        var first = Body(await GetAsync($"{Route}?limit=2", key));
        var second = Body(await GetAsync($"{Route}?limit=2&cursor={first["cursor"]}", key));

        // Assert
        IdsOf(first).Should().Equal(crawl, scrape.Id);
        first["has_more"]!.GetValue<bool>().Should().BeTrue();
        first["data"]![0]!["endpoint"]!.GetValue<string>().Should().Be("crawl");
        first["data"]![0]!["api_version"]!.GetValue<string>().Should().Be("v2");
        first["data"]![1]!["created_at"]!.GetValue<DateTimeOffset>().Should().Be(scrape.At);

        IdsOf(second).Should().Equal(parse.Id);
        second["cursor"].Should().BeNull();
        second["has_more"]!.GetValue<bool>().Should().BeFalse();
    }

    [Theory]
    [InlineData("search", 1)]
    [InlineData("parse", 1)]
    [InlineData("batch_scrape", 1)]
    [InlineData("crawl", 0)]
    [InlineData("agent", 0)]
    public async Task Given_An_Endpoint_Only_Its_Requests_Of_The_Key_Are_Listed(string endpoint, int count)
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var other = await IssueKeyAsync(Job.OtherKeyName);
        await EndedAsync(Batches, new { urls = NewSite().Urls(1) }, key);
        await StoreAsync(
            RecordOf(key, RequestKind.Search, hoursAgo: 1),
            RecordOf(key, RequestKind.Parse, hoursAgo: 1),
            RecordOf(other, RequestKind.Search, hoursAgo: 1));

        // Act
        var result = await GetAsync($"{Route}?endpoint={endpoint}", key);

        // Assert
        Body(result)["data"]!.AsArray().Should().HaveCount(count);
    }

    [Theory]
    [InlineData("limit=101", "limit")]
    [InlineData("cursor=nonsense", "cursor")]
    [InlineData("cursor=1~2", "cursor")]
    public async Task Given_What_Is_No_Limit_Or_Cursor_The_Refusal_Names_It(string query, string field)
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);

        // Act
        var result = await GetAsync($"{Route}?{query}", key, 400);

        // Assert
        result.Assert.CompatRefusal(field);
    }

    [Fact]
    public async Task Given_A_Page_That_Was_Read_The_Queue_Says_When()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var newest = RecordOf(key, RequestKind.Scrape, hoursAgo: 1);
        await StoreAsync(
            newest,
            RecordOf(key, RequestKind.Scrape, hoursAgo: 2),
            RecordOf(key, RequestKind.Crawl, hoursAgo: 0));

        // Act
        var result = await GetAsync(GetQueueStatusEndpoint.Route, key);

        // Assert
        Body(result)["mostRecentSuccess"]!.GetValue<DateTimeOffset>().Should().Be(newest.At);
    }

    [Fact]
    public async Task Given_No_Success_For_A_Day_The_Queue_Does_Not_Look_Further_Back()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        await StoreAsync(RecordOf(key, RequestKind.Scrape, hoursAgo: 25));

        // Act
        var result = await GetAsync(GetQueueStatusEndpoint.Route, key);

        // Assert
        Body(result)["mostRecentSuccess"].Should().BeNull();
    }

    private static IEnumerable<Guid> IdsOf(JsonNode part) =>
        part["data"]!.AsArray().Select(entry => entry!["id"]!.GetValue<Guid>());

    private RequestRecord RecordOf(IssuedApiKey key, RequestKind kind, int hoursAgo) =>
        RequestRecords.WithId(Service<Ids>().New()) with
        {
            KeyId = key.Id,
            Kind = kind,
            At = Service<TimeProvider>().GetUtcNow().AddHours(-hoursAgo)
        };

    private async Task StoreAsync(params RequestRecord[] records)
    {
        await using var session = Service<IDocumentStore>().LightweightSession();
        session.Store(records);
        await session.SaveChangesAsync(Ct);
    }
}
