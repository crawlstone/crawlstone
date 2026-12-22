using System.Text.Json.Nodes;
using Flint.Features.ApiKeys;
using Flint.Features.Jobs;
using Flint.Features.Jobs.Events;
using Flint.Features.Jobs.Running;
using Flint.Features.Jobs.Webhooks;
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

    protected WebhookReceiver NewReceiver() => new(Fixture.Site.NewHost());

    protected static JobWebhook StartOnly(WebhookReceiver receiver) =>
        receiver.Webhook with
        {
            Events = [WebhookEvent.Started]
        };

    // A batch whose pages come to their end in their order
    protected static BatchRequest OneByOne(JobWebhook webhook, params string[] urls) =>
        Batch(urls) with
        {
            Concurrency = 1,
            Webhook = webhook
        };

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

    protected Task<JobSummary> WaitForAsync(Guid id, Func<JobSummary, bool> isReached) =>
        WaitForAsync(id, () => Reader.GetAsync(id, Member, Ct), isReached);

    protected Task<IReadOnlyList<WebhookDelivery>> WaitForDeliveriesAsync(
        Guid id, Func<IReadOnlyList<WebhookDelivery>, bool> isReached) =>
        WaitForAsync(id, () => DeliveriesOfAsync(id), isReached);

    // Looks again whenever the job tells of a change, on whichever instance it runs
    private async Task<T> WaitForAsync<T>(Guid id, Func<Task<T>> read, Func<T, bool> isReached)
    {
        using var changed = new SemaphoreSlim(0);
        using var here = Service<ILiveFeed>().Subscribe(LiveTopics.Job(id), SignalAsync);
        using var there = Fixture.Other.Services
            .GetRequiredService<ILiveFeed>()
            .Subscribe(LiveTopics.Job(id), SignalAsync);

        while (true)
        {
            var state = await read();
            if (isReached(state)) return state;

            var isChanged = await changed.WaitAsync(Timeouts.Tracked, Ct);
            isChanged.Should().BeTrue("the job goes on, and it stands at {0}", state);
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

    protected async Task<IReadOnlyList<WebhookDelivery>> DeliveriesOfAsync(Guid id)
    {
        await using var session = NewSession();

        return await session
            .Query<WebhookDelivery>()
            .Where(delivery => delivery.JobId == id)
            .OrderBy(delivery => delivery.Number)
            .ToListAsync(Ct);
    }

    // Until somebody waits for the lock of that name, which the test holds
    protected async Task WaitForWaiterAsync(string name)
    {
        await using var session = NewSession();
        session.QueueSqlCommand(
            """
            do $$ begin
                while not exists (select from pg_locks
                    where locktype = 'advisory' and not granted
                    and (classid::bigint << 32) | objid::bigint = hashtextextended('NAME', 0))
                loop perform pg_sleep(0.01); end loop;
            end $$
            """.Replace("NAME", name, StringComparison.Ordinal));

        await session.SaveChangesAsync(Ct);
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
