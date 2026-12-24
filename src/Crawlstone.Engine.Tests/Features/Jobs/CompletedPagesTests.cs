using System.Text.Json.Nodes;
using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Jobs.Running;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Features.ApiKeys.Support;
using Crawlstone.Engine.Tests.Features.Jobs.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Features.Jobs;

// Who reads the completed pages of a job that runs misses none and gets none twice, in whatever order they end
public class CompletedPagesTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    [Fact]
    public async Task Given_Pages_That_End_In_Any_Order_Whoever_Follows_Next_Gets_Each_Once()
    {
        // Arrange
        const int count = 150;
        var key = await IssueKeyAsync(Job.KeyName);
        var site = NewSite();
        site.Answer = new ShuffledPages(count, Job.Seed).AnswerAsync;
        var id = await StartAsync(site, count, key);

        // Act
        var whole = FollowAsync(id, after => GetAsync(id, after, "limit=7&include=content", key));
        var brief = FollowAsync(id, after => GetAsync(id, after, "limit=3", key));
        var seen = await Task.WhenAll(whole, brief);
        var after = await FollowAsync(id, last => GetAsync(id, last, "include=content", key));

        // Assert
        after.Should().BeEquivalentTo(site.Urls(count));
        after.Should().NotEqual(site.Urls(count));
        seen[0].Should().Equal(after);
        seen[1].Should().Equal(after);
    }

    [Fact]
    public async Task Given_The_First_Page_Ends_Last_It_Comes_Behind_The_Others()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var held = new HeldPages(1);
        var site = NewSite();
        site.Answer = (request, ct) => request.Url.AbsolutePath is "/1"
            ? held.AnswerAsync(request, ct)
            : Task.FromResult(ScriptedSite.PageOf(request.Url));
        var id = await StartAsync(site, 5, key);
        await WaitForAsync(id, job => job.Completed == 4);

        // Act
        var first = await GetAsync(id, null, "limit=2", key);
        var second = await GetAsync(id, first.Next, "limit=2", key);
        held.Open();
        await WaitForEndAsync(id);

        var again = await GetAsync(id, first.Next, "limit=2", key);
        var third = await GetAsync(id, again.Next, "limit=2", key);
        var pages = await PagesOfAsync(id);

        // Assert
        second.Next.Should().BeNull();
        again.Urls.Should().Equal(second.Urls);
        first.Urls.Concat(second.Urls).Should().BeEquivalentTo(site.Urls(5)[1..]);
        third.Urls.Should().Equal(site.Url("/1"));
        third.Next.Should().BeNull();
        pages[0].Place.Should().Be(5);
    }

    [Fact]
    public async Task Given_Two_Instances_That_End_Pages_At_Once_Their_Places_Have_No_Gap()
    {
        // Arrange
        const int count = 20;
        var key = await IssueKeyAsync(Job.KeyName);
        var held = new HeldPages(1);
        var site = NewSite();
        site.Answer = held.AnswerAsync;
        var id = await StartAsync(site, count, key);
        var other = Fixture.Other.Services.GetRequiredService<PageFinisher>();
        var open = await PagesOfAsync(id);

        // Act
        var followed = FollowAsync(id, after => GetAsync(id, after, "limit=3", key));
        await Task.WhenAll(open.Select((page, index) => EndAsync(index % 2 == 0 ? Finisher : other, page)));
        var seen = await followed;
        held.Open();
        var pages = await PagesOfAsync(id);

        // Assert
        pages.Select(page => page.Place).Order().Should().Equal(Enumerable.Range(1, count).Cast<int?>());
        seen.Should().Equal(pages.OrderBy(page => page.Place).Select(page => page.Url.AbsoluteUri));
    }

    [Fact]
    public async Task Given_A_Page_That_Failed_It_Has_No_Place()
    {
        // Arrange
        var site = NewSite();
        site.Answer = (request, _) => request.Url.AbsolutePath is "/2"
            ? throw new CrawlstoneException(new CrawlstoneError(ErrorCode.TlsFailed, "Broken on purpose."))
            : Task.FromResult(ScriptedSite.PageOf(request.Url));

        var request = Batch(site.Urls(3)) with
        {
            Concurrency = 1
        };

        // Act
        var id = await StartAsync(request);
        await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);

        // Assert
        pages.Select(page => page.Place).Should().Equal(1, null, 2);
    }

    // As many pages at once as a job can have
    private async Task<Guid> StartAsync(ScriptedSite site, int pages, IssuedApiKey key)
    {
        var request = Batch(site.Urls(pages)) with
        {
            Concurrency = 20
        };

        var job = await Starter.StartBatchAsync(request, CallerOf(key), key: null, Ct);

        return job.Id;
    }

    private static Task EndAsync(PageFinisher finisher, JobPage page)
    {
        var outcome = new PageOutcome(ScriptedSite.PageOf(page.Url), Error: null, TimeSpan.Zero);

        return finisher.FinishAsync(page.JobId, page.Id, outcome, Ct);
    }

    private async Task<JobPart> GetAsync(Guid id, string? after, string query, IssuedApiKey key)
    {
        var cursor = after is null ? "" : $"&after={after}";
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url($"{GetJobEndpoint.UrlOf(id)}/pages?state=completed&{query}{cursor}");
            scenario.WithBearer(key.Secret);
        });

        var body = Body(result);

        return new JobPart([.. body["items"]!.AsArray().Select(UrlOf)], body["next"]?.GetValue<string>());
    }

    private static string UrlOf(JsonNode? page) => page!["url"]!.GetValue<string>();
}
