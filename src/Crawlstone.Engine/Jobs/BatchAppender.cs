using Crawlstone.Engine.Activity;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Options;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.Results;
using Crawlstone.Engine.Jobs.Runs;
using Crawlstone.Engine.Jobs.ValueObjects;
using FluentValidation;
using Marten;

namespace Crawlstone.Engine.Jobs;

/// <summary>
/// Adds addresses to a running batch, scraped with the options it was started with.
/// An address the batch already has is not added again.
/// </summary>
public sealed class BatchAppender(
    JobReader reader, JobChanges changes, RequestLog log, Ids ids, IValidator<BatchRequest> batchRules,
    IEnumerable<IJobGate> gates)
{
    private const string NoOptions = "{}";

    public Task<JobReference> AppendAsync(
        Guid id, IReadOnlyList<string> texts, bool ignoreInvalidUrls, Caller caller,
        CancellationToken cancellationToken) =>
        log.RecordAsync(RequestKind.Batch, caller, async entry =>
        {
            var added = new BatchRequest
            {
                Urls = texts
            };

            batchRules.ValidateOrRefuse(added);

            var urls = BatchUrls.Of(texts);
            if (urls.Pages is [var first, ..]) entry.Describe(first.Url, NoOptions);
            if (!ignoreInvalidUrls) urls.EnsureValid();

            await EnsureBatchAsync(id, caller, cancellationToken);
            foreach (var gate in gates) await gate.EnsureAllowedAsync(caller, cancellationToken);

            await AddAsync(id, urls.Pages, caller, cancellationToken);
            entry.Succeed([]);

            return new JobReference(
                Id: id,
                Kind: JobKind.Batch,
                Status: JobStatus.Running,
                Url: null,
                InvalidUrls: [.. urls.Invalid.Select(url => url.Text)]);
        });

    private async Task EnsureBatchAsync(Guid id, Caller caller, CancellationToken cancellationToken)
    {
        var job = await reader.GetOwnAsync(id, caller, cancellationToken);
        if (job.Kind is not JobKind.Batch)
            throw new CrawlstoneException(new CrawlstoneError(ErrorCode.NotFound, "There is no such job."));
    }

    private async Task AddAsync(
        Guid id, IReadOnlyList<JobAddress> pages, Caller caller, CancellationToken cancellationToken)
    {
        await using var session = changes.Open(caller.Name);
        var change = await changes.LockAsync(session, id, cancellationToken);
        if (change is not { Progress.RefusedBy: null })
            throw JobRefusals.Of("id", "This batch has ended. Start another one.");

        var job = await session.LoadAsync<Job>(id, cancellationToken);
        var known = await new KnownPages(session, id).FindAsync(pages, cancellationToken);
        var added = pages
            .Where(page => !known.Contains(page.Key))
            .ToList();
        if (added.Count == 0) return;

        if (change.Progress.Discovered + added.Count > BatchRequestValidator.MaxUrls)
            throw JobRefusals.Of(
                "urls", $"A batch takes up to {BatchRequestValidator.MaxUrls} URLs, those it has included.");

        foreach (var page in added)
        {
            change.Add(PageOf(id, change.Progress.Discovered + 1, page));
        }

        await change.AdvanceAsync(JobRequests.ConcurrencyOf(job!.Request), cancellationToken);
        await changes.SaveAsync(change, cancellationToken);
    }

    private JobPage PageOf(Guid jobId, int ordinal, JobAddress page) =>
        new()
        {
            Id = ids.New(),
            JobId = jobId,
            Ordinal = ordinal,
            Url = page.Url,
            UrlKey = page.Key
        };
}
