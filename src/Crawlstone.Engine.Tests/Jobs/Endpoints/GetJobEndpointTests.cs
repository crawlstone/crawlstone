using Crawlstone.Engine.Jobs.Endpoints;
using Crawlstone.Engine.Jobs.Options;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Jobs.Support;

namespace Crawlstone.Engine.Tests.Jobs.Endpoints;

public class GetJobEndpointTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    [Fact]
    public async Task Tells_How_Far_A_Running_Job_Is()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var held = new HeldPages(1);
        var site = NewSite();
        site.Answer = (request, ct) =>
            request.Url.AbsolutePath is "/1"
                ? Task.FromResult(ScriptedSite.PageOf(request.Url))
                : held.AnswerAsync(request, ct);

        var job = await Starter.StartBatchAsync(Batch(site.Urls(4)), CallerOf(key), key: null, Ct);
        await WaitForAsync(job.Id, summary => summary.Completed == 1);

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(GetJobEndpoint.UrlOf(job.Id));
            scenario.WithBearer(key.Secret);
        });

        held.Open();
        await WaitForEndAsync(job.Id);

        // Assert
        var body = Body(result);
        body["id"]!.GetValue<Guid>().Should().Be(job.Id);
        body["kind"]!.GetValue<string>().Should().Be("batch");
        body["status"]!.GetValue<string>().Should().Be("running");
        body["total"]!.GetValue<int>().Should().Be(4);
        body["completed"]!.GetValue<int>().Should().Be(1);
        body["failed"]!.GetValue<int>().Should().Be(0);
        body["startedAt"].Should().NotBeNull();
        body["finishedAt"].Should().BeNull();
        body["expiresAt"].Should().BeNull();
    }

    [Fact]
    public async Task Given_A_Job_That_Has_Ended_It_Says_Until_When_Its_Pages_Stay()
    {
        // Arrange
        var id = await StartAsync(Batch(NewSite().Url("/a")));

        // Act
        var job = await WaitForEndAsync(id);

        // Assert
        job.FinishedAt.Should().NotBeNull();
        job.ExpiresAt.Should().Be(Fixture.Clock.GetUtcNow().AddHours(new JobsOptions().RetentionHours));
    }

    [Theory]
    [InlineData("GET", "")]
    [InlineData("GET", "/pages")]
    [InlineData("DELETE", "")]
    public async Task Given_The_Job_Of_Another_Key_It_Is_Not_Found_And_Goes_On(string method, string path)
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var other = await IssueKeyAsync(Job.OtherKeyName);
        var held = new HeldPages(1);
        var site = NewSite();
        site.Answer = held.AnswerAsync;
        var job = await Starter.StartBatchAsync(Batch(site.Url("/a")), CallerOf(key), key: null, Ct);

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(GetJobEndpoint.UrlOf(job.Id) + path);
            scenario.ConfigureHttpContext(context => context.Request.Method = method);
            scenario.WithBearer(other.Secret);
            scenario.StatusCodeShouldBe(404);
        });

        held.Open();
        var ended = await WaitForEndAsync(job.Id);

        // Assert
        Body(result)["code"]!.GetValue<string>().Should().Be("not_found");
        ended.Status.Should().Be(JobStatus.Completed);
    }

    [Theory]
    [InlineData("0197f0a4-0000-7000-8000-000000000000")]
    [InlineData("nonsense")]
    public async Task Given_No_Such_Job_It_Is_Not_Found(string id)
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url($"{GetJobsEndpoint.Route}/{id}");
            scenario.WithBearer(key.Secret);
            scenario.StatusCodeShouldBe(404);
        });

        // Assert
        Body(result)["code"]!.GetValue<string>().Should().Be("not_found");
    }
}
