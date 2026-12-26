using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Jobs.Endpoints;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Jobs.Support;

namespace Crawlstone.Engine.Tests.Jobs.Endpoints;

public class DeleteJobEndpointTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    [Fact]
    public async Task Cancels_The_Job_And_Repeating_It_Answers_The_Same()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var held = new HeldPages(1);
        var site = NewSite();
        site.Answer = held.AnswerAsync;
        var job = await Starter.StartBatchAsync(Batch(site.Url("/a")), CallerOf(key), key: null, Ct);

        // Act
        var first = await DeleteAsync(job.Id, key);
        var second = await DeleteAsync(job.Id, key);

        // Assert
        Body(first)["status"]!.GetValue<string>().Should().Be("cancelled");
        second.ReadAsText().Should().Be(first.ReadAsText());
    }

    private Task<IScenarioResult> DeleteAsync(Guid id, IssuedApiKey key) =>
        Host.Scenario(scenario =>
        {
            scenario.Delete.Url(GetJobEndpoint.UrlOf(id));
            scenario.WithBearer(key.Secret);
        });
}
