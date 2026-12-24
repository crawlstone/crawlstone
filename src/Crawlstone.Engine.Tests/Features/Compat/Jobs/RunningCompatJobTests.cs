using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Tests.Features.Compat.Support;
using Crawlstone.Engine.Tests.Features.Jobs.Support;

namespace Crawlstone.Engine.Tests.Features.Compat.Jobs;

// A client that reads the documents of a job while it runs, by `next` or by its own count, gets each once
public class RunningCompatJobTests(JobsFixture fixture) : CompatJobsTestBase(fixture)
{
    [Fact]
    public async Task Given_Pages_That_End_In_Any_Order_Next_And_The_Own_Count_Bring_Each_Once()
    {
        // Arrange
        const int count = 150;
        var key = await IssueKeyAsync(Job.KeyName);
        var site = NewSite();
        site.Answer = new ShuffledPages(count, Job.Seed).AnswerAsync;
        var id = await StartedAsync(Batches, new { urls = site.Urls(count), maxConcurrency = 20 }, key);

        // Act
        var followed = FollowAsync(id, next => GetPartAsync(next ?? $"{Batches}/{id}", key));
        var counted = ReadWhileItRunsAsync(id, seen => AddByCountAsync(id, seen, key));
        var seen = await Task.WhenAll(followed, counted);
        var after = await FollowAsync(id, next => GetPartAsync(next ?? $"{Batches}/{id}", key));

        // Assert
        after.Should().BeEquivalentTo(site.Urls(count));
        after.Should().NotEqual(site.Urls(count));
        seen[0].Should().Equal(after);
        seen[1].Should().Equal(after);
    }

    [Fact]
    public async Task Given_The_First_Page_Ends_Last_The_Own_Count_Leads_To_It()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var held = new HeldPages(1);
        var site = NewSite();
        site.Answer = (request, ct) => request.Url.AbsolutePath is "/1"
            ? held.AnswerAsync(request, ct)
            : Task.FromResult(ScriptedSite.PageOf(request.Url));
        var id = await StartedAsync(Batches, new { urls = site.Urls(4) }, key);
        await WaitForAsync(id, job => job.Completed == 3);

        // Act
        var before = await GetPartAsync($"{Batches}/{id}", key);
        var nothing = await GetPartAsync($"{Batches}/{id}?skip=3", key);
        held.Open();
        await WaitForEndAsync(id);
        var rest = await GetPartAsync($"{Batches}/{id}?skip=3", key);

        // Assert
        before.Urls.Should().BeEquivalentTo(site.Urls(4)[1..]);
        before.Next.Should().BeNull();
        nothing.Urls.Should().BeEmpty();
        nothing.Next.Should().BeNull();
        rest.Urls.Should().Equal(site.Url("/1"));
    }

    private async Task AddByCountAsync(Guid id, List<string> seen, IssuedApiKey key)
    {
        JobPart part;

        do
        {
            part = await GetPartAsync($"{Batches}/{id}?skip={seen.Count}", key);
            seen.AddRange(part.Urls);
        }
        while (part.Urls.Count > 0);
    }

    private async Task<JobPart> GetPartAsync(string url, IssuedApiKey key)
    {
        var result = await GetAsync(url.Replace("http://localhost", ""), key);

        return new JobPart(SourcesOf(result), Body(result)["next"]?.GetValue<string>());
    }
}
