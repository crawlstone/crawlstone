using Crawlstone.Engine.Activity;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Extraction;
using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Options;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs.Crawls;
using Crawlstone.Engine.Jobs.Events;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.Results;
using Crawlstone.Engine.Jobs.Runs;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Jobs.Webhooks;
using Crawlstone.Engine.Scrape;
using Crawlstone.Engine.Scrape.Requests;
using FluentValidation;
using Marten;

namespace Crawlstone.Engine.Jobs;

// No Wolverine command: a request can hold secrets, which a queue would store in clear
/// <summary>
/// Starts jobs for both APIs and the dashboard.
/// A refusal is a <c>CrawlstoneException</c>.
/// </summary>
public sealed class JobStarter(
    JobChanges changes, JobRequests requests, IWebhookAddresses webhooks, IPageExtractors extractors, RequestLog log, Ids ids,
    TimeProvider time, IValidator<CrawlRequest> crawlRules, IValidator<BatchRequest> batchRules,
    IEnumerable<IJobGate> gates)
    : ICrawlStarter
{
    private const string NothingToScrape = "None of the URLs can be scraped.";

    /// <summary>
    /// Starts a batch, or finds the one the same caller started under this key.
    /// </summary>
    public Task<JobReference> StartBatchAsync(
        BatchRequest request, Caller caller, JobStartKey? key, CancellationToken cancellationToken,
        JobFacade facade = JobFacade.Native) =>
        StartBatchAsync(request, caller, key, new JobOrigin(facade, Warnings: []), cancellationToken);

    /// <summary>
    /// The same with what the job's status tells the caller about the start.
    /// </summary>
    public Task<JobReference> StartBatchAsync(
        BatchRequest request, Caller caller, JobStartKey? key, JobOrigin origin,
        CancellationToken cancellationToken) =>
        log.RecordAsync(RequestKind.Batch, caller, async entry =>
        {
            batchRules.ValidateOrRefuse(request);
            await EnsureServableAsync(request.Scrape, caller, cancellationToken);

            var urls = BatchUrls.Of(request.Urls);
            var started = requests.Seal(request, urls, caller.KeyId, origin.Facade) with
            {
                Warnings = origin.Warnings is [] ? null : origin.Warnings
            };
            if (urls.Pages is [var first, ..]) entry.Describe(first.Url, started.Request.GetRawText());
            if (!request.IgnoreInvalidUrls) urls.EnsureValid();
            await EnsureAllowedAsync(request.Webhook, cancellationToken);

            var batch = new NewJob(ids.New(), started, urls.Pages, request.Webhook, caller);
            var fingerprint = FingerprintOf(request, batch, caller, key);
            var job = await StartAsync(batch, fingerprint, key is { IsGuess: true }, cancellationToken);
            entry.Succeed([]);

            return job with
            {
                InvalidUrls = [.. urls.Invalid.Select(url => url.Text)]
            };
        });

    /// <summary>
    /// Starts a crawl, or finds the one the same caller started under this key.
    /// </summary>
    public Task<JobReference> StartCrawlAsync(
        CrawlRequest request, Caller caller, JobStartKey? key, CancellationToken cancellationToken,
        JobFacade facade = JobFacade.Native) =>
        StartCrawlAsync(request, caller, key, new JobOrigin(facade, Warnings: []), cancellationToken);

    /// <summary>
    /// The same with what the job's status tells the caller about the start.
    /// </summary>
    public Task<JobReference> StartCrawlAsync(
        CrawlRequest request, Caller caller, JobStartKey? key, JobOrigin origin,
        CancellationToken cancellationToken) =>
        log.RecordAsync(RequestKind.Crawl, caller, async entry =>
        {
            var crawl = Completed(request);
            Check(crawl);
            await EnsureServableAsync(crawl.Scrape, caller, cancellationToken);

            var started = requests.Seal(crawl, caller.KeyId, origin.Facade) with
            {
                Warnings = origin.Warnings is [] ? null : origin.Warnings
            };
            entry.Describe(crawl.Url, started.Request.GetRawText());
            await EnsureAllowedAsync(crawl.Webhook, cancellationToken);

            var start = new JobAddress(crawl.Url, CrawlAddress.KeyOf(crawl.Url, crawl));
            var job = new NewJob(ids.New(), started, [start], crawl.Webhook, caller);
            var fingerprint = FingerprintOf(request, job, caller, key);
            var reference = await StartAsync(job, fingerprint, key is { IsGuess: true }, cancellationToken);
            entry.Succeed([]);

            return reference;
        });

    /// <summary>
    /// Refuses what <c>StartCrawlAsync</c> would refuse, or finds the crawl of an earlier start under this key.
    /// For a caller to whom the rest of the request costs something; <c>null</c> when a new crawl may start.
    /// </summary>
    public async Task<JobReference?> CheckCrawlAsync(
        CrawlRequest request, Caller caller, JobStartKey? key, CancellationToken cancellationToken)
    {
        await EnsureStartableAsync(Completed(request), caller, cancellationToken);

        if (key is not null)
        {
            await using var session = changes.Open(caller.Name);
            var (id, bodyHash) = (key.IdFor(caller, JobKind.Crawl), BodyHashOf(request, key));
            var earlier = await FindKnownAsync(session, id, bodyHash, key.IsGuess, cancellationToken);
            if (earlier is not null) return ReferenceOf(earlier);
        }

        await AskGatesAsync(caller, cancellationToken);

        return null;
    }

    /// <summary>
    /// Refuses a caller who may not start new work at the moment.
    /// </summary>
    public async Task AskGatesAsync(Caller caller, CancellationToken cancellationToken)
    {
        foreach (var gate in gates) await gate.EnsureAllowedAsync(caller, cancellationToken);
    }

    private static CrawlRequest Completed(CrawlRequest request) =>
        request with
        {
            Url = TargetUrl.Complete(request.Url)
        };

    private async Task EnsureStartableAsync(CrawlRequest crawl, Caller caller, CancellationToken cancellationToken)
    {
        Check(crawl);
        await EnsureServableAsync(crawl.Scrape, caller, cancellationToken);
        await EnsureAllowedAsync(crawl.Webhook, cancellationToken);
    }

    private async Task EnsureServableAsync(ScrapeOptions scrape, Caller caller, CancellationToken cancellationToken)
    {
        var models = new ModelFormats(await extractors.GetAsync(caller, cancellationToken));
        models.EnsureServable(scrape.Formats);
    }

    private void Check(CrawlRequest crawl)
    {
        crawlRules.ValidateOrRefuse(crawl);

        // The rules of a single scrape, so a crawl starts wherever the scrape endpoint goes
        ScrapeRequestRules.Check(new ScrapeOptions().For(crawl.Url));
    }

    // Each delivery is checked again as it dials; this tells the caller now
    private async Task EnsureAllowedAsync(JobWebhook? webhook, CancellationToken cancellationToken)
    {
        if (webhook is not null) await webhooks.EnsureAllowedAsync(webhook.Url, cancellationToken);
    }

    private async Task<JobReference> StartAsync(
        NewJob job, JobStartFingerprint? fingerprint, bool isGuess, CancellationToken cancellationToken)
    {
        await using var session = changes.Open(job.StartedBy.Name);
        var earlier = await FindEarlierAsync(session, fingerprint, isGuess, cancellationToken);
        if (earlier is not null) return ReferenceOf(earlier);

        // Only for a new job, and before anything of it is stored
        await AskGatesAsync(job.StartedBy, cancellationToken);

        var change = changes.Start(session, job.Id);
        session.Events.StartStream<Job>(job.Id, job.Event);

        foreach (var (index, page) in job.Pages.Index())
        {
            change.Add(PageOf(job.Id, index + 1, page));
        }

        // Told with the pages there are, and before any of them goes out
        if (job.Webhook is { } webhook) change.ReportTo(webhook, job.Event.Facade);

        if (job.Pages.Count == 0) change.Fail(NothingToScrape);
        else await change.AdvanceAsync(JobRequests.ConcurrencyOf(job.Event.Request), cancellationToken);

        await changes.SaveAsync(change, cancellationToken);

        return new JobReference(job.Id, job.Event.Kind, change.Progress.Status, job.Event.Url, InvalidUrls: []);
    }

    // Two equal requests at the same time: the lock lets the second one see the job of the first
    private async Task<Job?> FindEarlierAsync(
        IDocumentSession session, JobStartFingerprint? fingerprint, bool isGuess, CancellationToken cancellationToken)
    {
        if (fingerprint is null) return null;

        await changes.LockAsync(session, $"crawlstone_job_start:{fingerprint.Id}", cancellationToken);
        var earlier = await FindKnownAsync(
            session, fingerprint.Id, fingerprint.BodyHash, isGuess, cancellationToken);
        if (earlier is null) session.Store(fingerprint);

        return earlier;
    }

    private async Task<Job?> FindKnownAsync(
        IDocumentSession session, string id, string bodyHash, bool isGuess, CancellationToken cancellationToken)
    {
        var known = await session.LoadAsync<JobStartFingerprint>(id, cancellationToken);
        if (known is null || known.ExpiresAt <= time.GetUtcNow()) return null;
        if (known.BodyHash != bodyHash) throw Conflict();

        var earlier = await session.LoadAsync<Job>(known.JobId, cancellationToken);

        return isGuess && earlier is { Status: JobStatus.Cancelled }
            ? null
            : earlier;
    }

    private JobStartFingerprint? FingerprintOf<TRequest>(
        TRequest request, NewJob job, Caller caller, JobStartKey? key) =>
        key is null
            ? null
            : new JobStartFingerprint
            {
                Id = key.IdFor(caller, job.Event.Kind),
                BodyHash = BodyHashOf(request, key),
                JobId = job.Id,
                ExpiresAt = time.GetUtcNow() + key.Lifetime
            };

    private static string BodyHashOf<TRequest>(TRequest request, JobStartKey key) =>
        key.BodyHash ?? JobStartKey.BodyHashOf(request);

    private JobPage PageOf(Guid jobId, int ordinal, JobAddress page) =>
        new()
        {
            Id = ids.New(),
            JobId = jobId,
            Ordinal = ordinal,
            Url = page.Url,
            UrlKey = page.Key
        };

    private static JobReference ReferenceOf(Job job) =>
        new(job.Id, job.Kind, job.Status, job.Url, InvalidUrls: [])
        {
            EarlierRequest = job.Request
        };

    private static CrawlstoneException Conflict() =>
        new(new CrawlstoneError(
            ErrorCode.IdempotencyConflict, "This idempotency key was used for another request. Send a new one."));

    private sealed record NewJob(
        Guid Id,
        JobStarted Event,
        IReadOnlyList<JobAddress> Pages,
        JobWebhook? Webhook,
        Caller StartedBy
    );
}
