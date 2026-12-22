using System.Text.Json.Nodes;
using Flint.Features.ApiKeys;
using Flint.Features.Jobs;
using Flint.Features.Jobs.Events;
using Flint.Features.Jobs.Running;
using Flint.Features.Mapping;
using Flint.Infrastructure.Callers;
using Flint.Infrastructure.Live;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Features.Jobs.Support;

[Collection(nameof(JobsTestCollection))]
public abstract class JobsTestBase(JobsFixture fixture) : TestBase(fixture)
{
    protected new JobsFixture Fixture { get; } = fixture;

    protected JobsTestData Job => Data.Of<JobsTestData>();

    protected Caller Member => new(CallerKind.User, null, Job.Member);

    protected JobStarter Starter => Service<JobStarter>();

    protected JobReader Reader => Service<JobReader>();

    protected JobCanceller Canceller => Service<JobCanceller>();

    protected JobSweep Sweep => Service<JobSweep>();

    protected PageFinisher Finisher => Service<PageFinisher>();

    protected ScriptedSite NewSite() => Fixture.Sites.New();

    protected T Service<T>() where T : notnull => Host.Services.GetRequiredService<T>();

    protected static BatchRequest Batch(params string[] urls) =>
        new()
        {
            Urls = urls
        };

    // Without a look for sitemaps, which only the real test site has
    protected static CrawlRequest Crawl(string url) =>
        new()
        {
            Url = new Uri(url),
            Sitemap = SitemapMode.Skip
        };

    protected async Task<Guid> StartAsync(CrawlRequest request)
    {
        var job = await Starter.StartCrawlAsync(request, Member, key: null, Ct);
        return job.Id;
    }

    protected async Task<Guid> StartAsync(BatchRequest request)
    {
        var job = await Starter.StartBatchAsync(request, Member, key: null, Ct);
        return job.Id;
    }

    protected Task<JobSummary> WaitForEndAsync(Guid id) => WaitForAsync(id, job => job.Status is not JobStatus.Running);

    // Looks again whenever the job tells of a change, on whichever instance it runs
    protected async Task<JobSummary> WaitForAsync(Guid id, Func<JobSummary, bool> isReached)
    {
        using var changed = new SemaphoreSlim(0);
        using var here = Service<ILiveFeed>().Subscribe(LiveTopics.Job(id), SignalAsync);
        using var there = Fixture.Other.Services
            .GetRequiredService<ILiveFeed>()
            .Subscribe(LiveTopics.Job(id), SignalAsync);

        while (true)
        {
            var job = await Reader.GetAsync(id, Member, Ct);
            if (isReached(job)) return job;

            var isChanged = await changed.WaitAsync(Timeouts.Tracked, Ct);
            isChanged.Should().BeTrue("the job goes on, and it stands at {0}", job);
        }

        Task SignalAsync(LiveUpdate update)
        {
            changed.Release();
            return Task.CompletedTask;
        }
    }

    protected async Task<IReadOnlyList<JobPage>> PagesOfAsync(Guid id)
    {
        await using var session = NewSession();

        return await session
            .Query<JobPage>()
            .Where(page => page.JobId == id)
            .OrderBy(page => page.Ordinal)
            .ToListAsync(Ct);
    }

    protected Task<IssuedApiKey> IssueKeyAsync(string name) =>
        Service<ApiKeyAdministration>().IssueAsync(new IssueApiKey(name), Member, Ct);

    protected static Caller CallerOf(IssuedApiKey key) => new(CallerKind.ApiKey, key.Id, key.Name);

    protected static JsonNode Body(IScenarioResult result) => JsonNode.Parse(result.ReadAsText())!;

    // The events that end a job
    protected async Task<IReadOnlyList<Type>> EndsOfAsync(Guid id)
    {
        var events = await FetchStreamAsync(id);

        return [.. events.Select(e => e.EventType).Where(type => type != typeof(JobStarted))];
    }
}
