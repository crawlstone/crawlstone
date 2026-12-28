using System.Text.Json.Nodes;
using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Infrastructure.LiveData;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Jobs.Events;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.Results;
using Crawlstone.Engine.Jobs.Runs;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Jobs.Webhooks;
using Crawlstone.Engine.Map.Requests;
using Crawlstone.Engine.Scrape.Requests;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Jobs.Support;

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

    // For the `Act` of a site whose pages run their actions
    protected static void Begin(ActionProgress progress) => progress.Begin("action 1, `click`", 0, 1);

    protected static ScrapeOptions Clicking() =>
        new()
        {
            Browser = new BrowserOptions { Actions = [new ClickAction { Selector = "#send" }] }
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

    protected async Task<Guid> StartAsync(BatchRequest request, IssuedApiKey key)
    {
        var job = await Starter.StartBatchAsync(request, CallerOf(key), key: null, Ct);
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

    // The addresses of the completed pages as a client gets them that follows `next` while the job runs. At the end of
    // what there is it asks the last part again, which has grown since
    protected Task<IReadOnlyList<string>> FollowAsync(Guid id, Func<string?, Task<JobPart>> ask)
    {
        string? last = null;
        var known = 0;

        return ReadWhileItRunsAsync(id, async seen =>
        {
            JobPart part;

            do
            {
                part = await ask(last);
                seen.AddRange(part.Urls.Skip(known));
                (last, known) = part.Next is null
                    ? (last, part.Urls.Count)
                    : (part.Next, 0);
            }
            while (part.Next is not null);
        });
    }

    // Reads whenever there is more, and once more after the end
    protected async Task<IReadOnlyList<string>> ReadWhileItRunsAsync(Guid id, Func<List<string>, Task> read)
    {
        var seen = new List<string>();
        JobSummary job;

        do
        {
            job = await WaitForAsync(
                id, state => state.Status is not JobStatus.Running || state.Completed > seen.Count);
            await read(seen);
        }
        while (job.Status is JobStatus.Running);

        return seen;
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
