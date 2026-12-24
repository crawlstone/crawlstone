using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Tests.Features.ApiKeys.Support;
using Crawlstone.Engine.Tests.Features.Jobs.Support;

namespace Crawlstone.Engine.Tests.Features.Jobs;

public class GetJobsEndpointTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    [Fact]
    public async Task Lists_The_Jobs_Of_The_Key_Part_By_Part_The_Newest_First()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var other = await IssueKeyAsync(Job.OtherKeyName);
        var started = new List<Guid>();

        foreach (var _ in Enumerable.Range(0, 3))
        {
            Fixture.Clock.Advance(TimeSpan.FromMilliseconds(1));
            started.Add(await StartAsync(key));
        }

        await StartAsync(other);

        // Act
        var first = await GetAsync("?limit=2", key);
        var second = await GetAsync($"?limit=2&after={Body(first)["next"]!.GetValue<string>()}", key);

        // Assert
        started.Reverse();
        IdsOf(first).Should().Equal(started[..2]);
        IdsOf(second).Should().Equal(started[2..]);
        Body(second)["next"].Should().BeNull();
    }

    [Theory]
    [InlineData("?status=completed", 1)]
    [InlineData("?status=cancelled", 0)]
    [InlineData("?kind=batch&status=completed", 1)]
    [InlineData("?kind=crawl", 0)]
    public async Task Given_A_Filter_Only_What_Fits_Is_Listed(string query, int count)
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        await WaitForEndAsync(await StartAsync(key));

        // Act
        var result = await GetAsync(query, key);

        // Assert
        IdsOf(result).Should().HaveCount(count);
    }

    [Theory]
    [InlineData("?limit=0")]
    [InlineData("?limit=201")]
    [InlineData("?limit=many")]
    [InlineData("?after=nonsense")]
    [InlineData("?status=broken")]
    [InlineData("?kind=broken")]
    public async Task Given_A_Broken_Query_It_Is_Refused(string query)
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);

        // Act
        var result = await GetAsync(query, key, 400);

        // Assert
        Body(result)["code"]!.GetValue<string>().Should().Be("invalid_request");
    }

    [Theory]
    [InlineData("limit")]
    [InlineData("status")]
    [InlineData("kind")]
    public async Task Given_A_Value_That_Cannot_Be_Read_The_Problem_Names_The_Parameter_Alone(string parameter)
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);

        // Act
        var result = await GetAsync($"?{parameter}={Job.Secret}", key, 400);

        // Assert
        result.ReadAsText().Should().NotContain(Job.Secret);
        Body(result)["parameter"]!.GetValue<string>().Should().Be(parameter);
        Body(result)["detail"]!.GetValue<string>().Should().Be($"The value of `{parameter}` can't be read.");
    }

    private async Task<Guid> StartAsync(IssuedApiKey key)
    {
        var job = await Starter.StartBatchAsync(Batch(NewSite().Url("/a")), CallerOf(key), key: null, Ct);
        return job.Id;
    }

    private Task<IScenarioResult> GetAsync(string query, IssuedApiKey key, int status = 200) =>
        Host.Scenario(scenario =>
        {
            scenario.Get.Url(GetJobsEndpoint.Route + query);
            scenario.WithBearer(key.Secret);
            scenario.StatusCodeShouldBe(status);
        });

    private static List<Guid> IdsOf(IScenarioResult result) =>
        [.. Body(result)["items"]!.AsArray().Select(job => job!["id"]!.GetValue<Guid>())];
}
