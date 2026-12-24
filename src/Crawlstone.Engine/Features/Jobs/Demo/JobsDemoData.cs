using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Jobs.Events;
using Crawlstone.Engine.Features.Jobs.Requests;
using Crawlstone.Engine.Features.Jobs.Webhooks;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Infrastructure.DemoData;
using Marten;

namespace Crawlstone.Engine.Features.Jobs.Demo;

/// <summary>
/// Jobs in every state with their pages and webhook events, with the same ids every time. What would run out is dated
/// ahead, so the sweep neither ends nor empties them for a while, and nothing is ever fetched or sent.
/// </summary>
internal sealed class JobsDemoData(
    IDocumentStore store, TimeProvider time, JobRequests requests, ApiKeyAdministration keys)
    : IDemoData
{
    private const string Member = "Anna Gruber";

    private static readonly TimeSpan Ahead = TimeSpan.FromDays(30);

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var keyIds = await ReadKeysAsync(cancellationToken);

        foreach (var demo in DemoJobs.All)
        {
            await SeedAsync(demo, now, keyIds, cancellationToken);
        }
    }

    private async Task<IReadOnlyDictionary<string, Guid>> ReadKeysAsync(CancellationToken cancellationToken)
    {
        var overviews = await keys.ListAsync(cancellationToken);

        return overviews
            .GroupBy(overview => overview.Key.Name)
            .ToDictionary(group => group.Key, group => group.First().Key.Id);
    }

    // A session each, so the job of 3,000 pages goes on its own
    private async Task SeedAsync(
        DemoJob demo, DateTimeOffset now, IReadOnlyDictionary<string, Guid> keyIds,
        CancellationToken cancellationToken)
    {
        var startedAt = now.AddMinutes(-demo.MinutesAgo);
        var pages = DemoPages.Of(demo, startedAt);
        var keyId = demo.Key is { } name && keyIds.TryGetValue(name, out var found) ? found : (Guid?)null;
        var job = JobOf(demo, startedAt, keyId, now);

        await using var session = store.LightweightSession();
        session.Store(job);
        session.Store(ProgressOf(demo, job, now));
        if (pages.Count > 0) session.Store(pages.ToArray());

        if (demo.HasWebhook)
            session.Store(DemoDeliveries.Of(demo, pages, startedAt, now.Add(Ahead)).ToArray());

        await session.SaveChangesAsync(cancellationToken);
    }

    private Job JobOf(DemoJob demo, DateTimeOffset startedAt, Guid? keyId, DateTimeOffset now)
    {
        var sealedRequest = SealedRequestOf(demo, keyId);
        DateTimeOffset? finishedAt = demo.Status is JobStatus.Running
            ? null
            : startedAt.AddSeconds(Math.Min(demo.Total * 2 + 3, demo.MinutesAgo * 30));

        return new Job
        {
            Id = demo.Id,
            Kind = demo.Kind,
            Status = demo.Status,
            Url = sealedRequest.Url,
            Host = sealedRequest.Host,
            Request = sealedRequest.Request,
            ProtectedRequest = sealedRequest.ProtectedRequest,
            KeyId = keyId,
            StartedBy = keyId is null ? Member : demo.Key,
            StartedAt = startedAt,
            FinishedAt = finishedAt,
            ExpiresAt = finishedAt is null
                ? null
                : demo.IsExpired
                    ? finishedAt.Value.AddDays(1)
                    : now.Add(Ahead),
            Error = demo.Error,
            Total = demo.Total,
            Completed = demo.Completed,
            Failed = demo.Failed,
            WithoutActions = demo.WithoutActions
        };
    }

    // As a start would seal it, so the pages of the dashboard read it like any other
    private JobStarted SealedRequestOf(DemoJob demo, Guid? keyId)
    {
        var webhook = demo.HasWebhook
            ? new JobWebhook
            {
                Url = new Uri("https://hooks.example/crawlstone")
            }
            : null;

        if (demo.Kind is JobKind.Crawl)
        {
            var crawl = new CrawlRequest
            {
                Url = demo.Address,
                Limit = Math.Max(demo.Total, 100),
                MaxDepth = 3,
                ExternalLinks = demo.WithoutActions > 0,
                Scrape = ScrapeOf(demo),
                Webhook = webhook
            };

            return requests.Seal(crawl, keyId);
        }

        var urls = Enumerable
            .Range(1, Math.Max(demo.Total, 1))
            .Select(ordinal => DemoPages.AddressOf(demo, ordinal).AbsoluteUri)
            .ToList();
        var batch = new BatchRequest
        {
            Urls = urls,
            Webhook = webhook
        };

        return requests.Seal(batch, BatchUrls.Of(urls), keyId);
    }

    private static ScrapeOptions ScrapeOf(DemoJob demo) =>
        new()
        {
            Browser = new BrowserOptions
            {
                Actions = demo.WithoutActions > 0
                    ? [new ClickAction { Selector = "#accept-cookies" }]
                    : []
            }
        };

    private static JobProgress ProgressOf(DemoJob demo, Job job, DateTimeOffset now)
    {
        var dispatched = Math.Min(demo.Open, 4);

        return new JobProgress
        {
            Id = job.Id,
            Status = demo.Status,
            Discovered = demo.Total + demo.Skipped,
            Pending = demo.Open - dispatched,
            Dispatched = dispatched,
            Completed = demo.Completed,
            Failed = demo.Failed,
            Skipped = demo.Skipped,
            WithoutActions = demo.WithoutActions,
            WebhookEvents = demo.HasWebhook ? Enum.GetValues<WebhookEvent>() : [],
            WebhookCount = demo.HasWebhook ? demo.Completed + demo.Failed + 2 : 0,
            // Ahead, so the sweep does not take a running demo job for one that stands still
            LastProgressAt = now.Add(Ahead),
            PagesExpireAt = job.ExpiresAt is null || demo.IsExpired ? null : job.ExpiresAt
        };
    }
}
