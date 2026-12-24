using System.Text.Json.Nodes;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Tests.Features.Compat.Support;
using Crawlstone.Engine.Tests.Features.Jobs.Support;
using Crawlstone.Engine.Tests.Infrastructure.Errors.Support;

namespace Crawlstone.Engine.Tests.Features.Compat.Jobs;

public class CancelCompatJobTests(JobsFixture fixture) : CompatJobsTestBase(fixture)
{
    private const string Cancelled = """{ "success": true, "status": "cancelled" }""";

    [Theory]
    [InlineData(Crawls)]
    [InlineData(Batches)]
    public async Task Given_A_Job_That_Runs_It_Is_Cancelled(string route)
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = HeldSite();
        var id = await StartedAsync(route, new { url = site.Url("/1"), urls = site.Urls(2), sitemap = "skip" }, key);

        // Act
        var result = await DeleteAsync($"{route}/{id}", key);
        var status = await GetAsync($"{route}/{id}", key);

        // Assert
        JsonNode.DeepEquals(Body(result), JsonNode.Parse(Cancelled)).Should().BeTrue(result.ReadAsText());
        Body(status)["status"]!.GetValue<string>().Should().Be("cancelled");
        Body(status)["next"].Should().BeNull();
    }

    [Fact]
    public async Task Given_A_Job_That_Has_Ended_The_Answer_Is_404()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var id = await EndedAsync(Batches, new { urls = NewSite().Urls(1) }, key);

        // Act
        var result = await DeleteAsync($"{Batches}/{id}", key, 404);

        // Assert
        result.Assert.CompatError("NOT_FOUND");
    }

    [Fact]
    public async Task Given_A_Job_Of_Another_Key_It_Is_Not_Found_And_Goes_On()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var other = await IssueKeyAsync(Job.OtherKeyName);
        var id = await StartedAsync(Batches, new { urls = HeldSite().Urls(1) }, key);

        // Act
        var result = await DeleteAsync($"{Batches}/{id}", other, 404);
        var job = await Reader.GetAsync(id, CallerOf(key), Ct);

        // Assert
        result.Assert.CompatError("NOT_FOUND");
        job.Status.Should().Be(JobStatus.Running);
    }

    [Fact]
    public async Task Given_A_Batch_The_Crawl_Route_Does_Not_Cancel_It()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var id = await StartedAsync(Batches, new { urls = HeldSite().Urls(1) }, key);

        // Act
        await DeleteAsync($"{Crawls}/{id}", key, 404);
        var job = await Reader.GetAsync(id, CallerOf(key), Ct);

        // Assert
        job.Status.Should().Be(JobStatus.Running);
    }
}
