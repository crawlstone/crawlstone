using Flint.Features.Activity;
using Flint.Features.Jobs.Events;
using Flint.Features.Jobs.Requests;
using Flint.Features.Jobs.Running;
using Flint.Infrastructure.Callers;
using Flint.Infrastructure.Errors;
using Flint.Infrastructure.Persistence;
using Marten;

namespace Flint.Features.Jobs;

/// <summary>
/// Starts jobs for both APIs and the dashboard. A refusal is a `FlintException`. No Wolverine command: a request can
/// hold secrets, which a queue would store in clear.
/// </summary>
public sealed class JobStarter(
    JobChanges changes, JobRequests requests, RequestLog log, Ids ids, TimeProvider time)
{
    private const string NothingToScrape = "None of the URLs can be scraped.";

    /// <summary>Starts a batch, or finds the one the same caller started under this key.</summary>
    public Task<JobReference> StartBatchAsync(
        BatchRequest request, Caller caller, JobStartKey? key, CancellationToken cancellationToken) =>
        log.RecordAsync(RequestKind.Batch, caller, async entry =>
        {
            BatchRules.Check(request);

            var urls = BatchUrls.Of(request.Urls);
            var started = requests.Seal(request, urls, caller.KeyId);
            if (urls.Pages is [var first, ..]) entry.Describe(first.Url, started.Request.GetRawText());
            if (!request.IgnoreInvalidUrls) urls.EnsureValid();

            var id = ids.New();
            var batch = new NewBatch(
                Id: id,
                Event: started,
                Pages: urls.Pages,
                Concurrency: request.Concurrency,
                StartedBy: caller.Name,
                Fingerprint: key is null ? null : FingerprintOf(request, caller, key, id));

            var job = await StartAsync(batch, cancellationToken);
            entry.Succeed([]);

            return job with
            {
                InvalidUrls = [.. urls.Invalid.Select(url => url.Text)]
            };
        });

    private async Task<JobReference> StartAsync(NewBatch batch, CancellationToken cancellationToken)
    {
        await using var session = changes.Open(batch.StartedBy);
        var earlier = await FindEarlierAsync(session, batch.Fingerprint, cancellationToken);
        if (earlier is not null) return ReferenceOf(earlier);

        var change = changes.Start(session, batch.Id);
        session.Events.StartStream<Job>(batch.Id, batch.Event);

        foreach (var (index, page) in batch.Pages.Index())
        {
            change.Add(PageOf(batch.Id, index + 1, page));
        }

        if (batch.Pages.Count == 0) change.Fail(NothingToScrape);
        else await change.AdvanceAsync(batch.Concurrency, cancellationToken);

        await changes.SaveAsync(change, cancellationToken);

        return new JobReference(batch.Id, batch.Event.Kind, change.Progress.Status, batch.Event.Url, InvalidUrls: []);
    }

    // Two equal requests at the same time: the lock lets the second one see the job of the first
    private async Task<Job?> FindEarlierAsync(
        IDocumentSession session, JobStartFingerprint? fingerprint, CancellationToken cancellationToken)
    {
        if (fingerprint is null) return null;

        await changes.LockAsync(session, $"flint_job_start:{fingerprint.Id}", cancellationToken);
        var known = await session.LoadAsync<JobStartFingerprint>(fingerprint.Id, cancellationToken);

        if (known is null || known.ExpiresAt <= time.GetUtcNow())
        {
            session.Store(fingerprint);
            return null;
        }

        if (known.BodyHash != fingerprint.BodyHash) throw Conflict();

        return await session.LoadAsync<Job>(known.JobId, cancellationToken);
    }

    private JobStartFingerprint FingerprintOf(BatchRequest request, Caller caller, JobStartKey key, Guid jobId) =>
        new()
        {
            Id = key.IdFor(caller, JobKind.Batch),
            BodyHash = JobStartKey.BodyHashOf(request),
            JobId = jobId,
            ExpiresAt = time.GetUtcNow() + key.Lifetime
        };

    private JobPage PageOf(Guid jobId, int ordinal, BatchPage page) =>
        new()
        {
            Id = ids.New(),
            JobId = jobId,
            Ordinal = ordinal,
            Url = page.Url,
            UrlKey = page.Key
        };

    private static JobReference ReferenceOf(Job job) => new(job.Id, job.Kind, job.Status, job.Url, InvalidUrls: []);

    private static FlintException Conflict() =>
        new(new FlintError(
            ErrorCode.IdempotencyConflict, "This idempotency key was used for another request. Send a new one."));

    private sealed record NewBatch(
        Guid Id,
        JobStarted Event,
        IReadOnlyList<BatchPage> Pages,
        int? Concurrency,
        string StartedBy,
        JobStartFingerprint? Fingerprint
    );
}
