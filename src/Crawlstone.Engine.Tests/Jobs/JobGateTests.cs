using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Firecrawl.Endpoints;
using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Jobs.Endpoints;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Tests.Firecrawl.Support;
using Crawlstone.Engine.Tests.Jobs.Support;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Jobs;

public class JobGateTests(JobsFixture fixture) : CompatJobsTestBase(fixture)
{
    [Theory]
    [InlineData(PostCrawlEndpoint.Route, "payment_required")]
    [InlineData(PostBatchEndpoint.Route, "payment_required")]
    [InlineData(Crawls, "PAYMENT_REQUIRED")]
    [InlineData(Batches, "PAYMENT_REQUIRED")]
    public async Task Given_A_Refusing_Gate_A_Start_Answers_402_And_Stores_No_Job(string route, string code)
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var url = NewSite().Url("/a");
        object body = route.Contains("crawl", StringComparison.Ordinal)
            ? new { url }
            : new { urls = new[] { url } };

        Fixture.Gate.Close(key.Name);

        // Act
        var result = await StartAsync(route, body, key, 402);
        var jobs = await JobsOfAsync(key.Name);

        // Assert
        Body(result)["code"]!.GetValue<string>().Should().Be(code);
        jobs.Should().BeEmpty();
    }

    // This host has no model, which a request that gets as far as one is told
    [Theory]
    [InlineData(PostCompatCrawlEndpoint.Route)]
    [InlineData(PostParamsPreviewEndpoint.Route)]
    public async Task Given_A_Refusing_Gate_No_Model_Is_Asked_To_Plan_A_Crawl(string route)
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        Fixture.Gate.Close(key.Name);

        // Act
        var result = await StartAsync(route, new { url = NewSite().Url("/a"), prompt = "Only the blog." }, key, 402);

        // Assert
        Body(result)["code"]!.GetValue<string>().Should().Be("PAYMENT_REQUIRED");
    }

    [Fact]
    public async Task Given_A_Refusing_Gate_An_Append_Adds_No_Page()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = HeldSite();
        var id = await StartedAsync(Batches, new { urls = site.Urls(1) }, key);
        Fixture.Gate.Close(key.Name);

        // Act
        await StartAsync(Batches, new { urls = site.Urls(3), appendToId = id }, key, 402);
        var pages = await PagesOfAsync(id);

        // Assert
        pages.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Gate_That_Refuses_Now_A_Repeated_Start_Finds_Its_Job()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var body = new { urls = NewSite().Urls(1) };
        var first = await StartAsync(Batches, body, key, idempotencyKey: Job.IdempotencyKey);
        Fixture.Gate.Close(key.Name);

        // Act
        var repeated = await StartAsync(Batches, body, key, idempotencyKey: Job.IdempotencyKey);
        await WaitForEndAsync(IdOf(first));

        // Assert
        IdOf(repeated).Should().Be(IdOf(first));
    }

    [Fact]
    public async Task Given_A_Refused_Start_Its_Idempotency_Key_Is_Still_Free()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = NewSite();
        Fixture.Gate.Close(key.Name);
        await StartAsync(Batches, new { urls = site.Urls(1) }, key, 402, Job.IdempotencyKey);
        Fixture.Gate.Open(key.Name);

        // Act
        var result = await StartAsync(Batches, new { urls = site.Urls(2) }, key, idempotencyKey: Job.IdempotencyKey);
        var job = await WaitForEndAsync(IdOf(result));

        // Assert
        job.Total.Should().Be(2);
    }

    [Fact]
    public async Task Given_No_Gate_The_Job_Starts()
    {
        // Arrange
        var other = Fixture.Other.Services.GetRequiredService<JobStarter>();
        Fixture.Gate.Close(Job.Member);

        // Act
        var started = await other.StartBatchAsync(Batch(NewSite().Urls(1)), Member, key: null, Ct);
        var job = await WaitForEndAsync(started.Id);

        // Assert
        job.Completed.Should().Be(1);
    }

    private async Task<IReadOnlyList<Job>> JobsOfAsync(string startedBy)
    {
        await using var session = NewSession();

        return await session
            .Query<Job>()
            .Where(job => job.StartedBy == startedBy)
            .ToListAsync(Ct);
    }
}
