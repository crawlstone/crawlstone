using Crawlstone.Engine.Activity;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Activity.Queries;
using Crawlstone.Engine.Firecrawl.Requests;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.Results;
using Crawlstone.Engine.Jobs.ValueObjects;

namespace Crawlstone.Engine.Firecrawl.Account;

// Jobs come from their own list: the request log knows the request that started one, under another id
internal sealed class CompatActivityReader(IRequestLogReader log, JobReader jobs, TimeProvider time)
    : ICompatActivityReader
{
    private const int DefaultLimit = 50;
    private const int MaxLimit = 100;
    private const string Crawl = "crawl";
    private const string Batch = "batch_scrape";
    private static readonly TimeSpan Window = TimeSpan.FromHours(24);

    private static readonly Dictionary<string, RequestKind> Logged =
        new(StringComparer.Ordinal)
        {
            ["scrape"] = RequestKind.Scrape,
            ["search"] = RequestKind.Search,
            ["map"] = RequestKind.Map,
            ["parse"] = RequestKind.Parse
        };

    // An endpoint Crawlstone lacks has no requests, which is no mistake of the caller's
    public async Task<CompatActivities> ListAsync(
        CompatActivityFilter filter, Caller caller, CancellationToken cancellationToken)
    {
        if (filter.Limit is < 1 or > MaxLimit)
            throw CompatRefusals.Of("limit", $"The limit must be between 1 and {MaxLimit}.");

        var count = filter.Limit ?? DefaultLimit;
        var start = ActivityCursor.Of(filter.Cursor);
        var requests = await RequestsAsync(filter.Endpoint, count, start, caller, cancellationToken);
        var started = await JobsAsync(filter.Endpoint, count, start, caller, cancellationToken);

        return Merged(requests, started, count, start);
    }

    private async Task<RequestSlice> RequestsAsync(
        string? endpoint, int count, ActivityCursor start, Caller caller, CancellationToken cancellationToken)
    {
        var kinds = Logged
            .Where(kind => endpoint is null || kind.Key == endpoint)
            .Select(kind => kind.Value)
            .ToList();
        if (kinds.Count == 0) return new RequestSlice([], null);

        var filter = new RequestFilter
        {
            KeyId = caller.KeyId,
            Kinds = kinds,
            Window = Window
        };

        return await log.ListAsync(filter, start.InLog, count, cancellationToken);
    }

    private async Task<ItemPage<JobSummary>> JobsAsync(
        string? endpoint, int count, ActivityCursor start, Caller caller, CancellationToken cancellationToken)
    {
        if (endpoint is not (null or Crawl or Batch)) return new ItemPage<JobSummary>([], null);

        JobKind? kind = endpoint switch
        {
            Crawl => JobKind.Crawl,
            Batch => JobKind.Batch,
            _ => null
        };
        var after = start.InJobs is { } last
            ? ListRules.CursorOf(last)
            : null;
        var page = await jobs.ListOwnAsync(new JobFilter(kind, null, after, count), caller, cancellationToken);

        var from = time.GetUtcNow() - Window;
        var recent = page.Items
            .Where(job => job.StartedAt >= from)
            .ToList();
        var next = recent.Count == page.Items.Count
            ? page.Next
            : null;

        return new ItemPage<JobSummary>(recent, next);
    }

    // Step by step, so the cursor of each list stands behind the last entry taken of it
    private static CompatActivities Merged(
        RequestSlice requests, ItemPage<JobSummary> jobs, int count, ActivityCursor start)
    {
        var (inLog, inJobs) = (0, 0);
        var merged = new List<CompatActivity>();
        var end = start;

        while (merged.Count < count && (inLog < requests.Records.Count || inJobs < jobs.Items.Count))
        {
            var request = requests.Records.ElementAtOrDefault(inLog);
            var job = jobs.Items.ElementAtOrDefault(inJobs);

            if (job is null || request?.At >= job.StartedAt)
            {
                merged.Add(ActivityOf(request!));
                end = end with { InLog = RequestSlice.CursorAfter(request!) };
                inLog++;
            }
            else
            {
                merged.Add(ActivityOf(job));
                end = end with { InJobs = job.Id };
                inJobs++;
            }
        }

        var hasMore = inLog < requests.Records.Count || inJobs < jobs.Items.Count
            || requests.NextCursor is not null || jobs.Next is not null;

        return new CompatActivities(merged, hasMore ? $"{end}" : null);
    }

    private static CompatActivity ActivityOf(RequestRecord record) =>
        new(
            Id: record.Id,
            Endpoint: Logged.First(kind => kind.Value == record.Kind).Key,
            CreatedAt: record.At,
            Target: record.Target);

    private static CompatActivity ActivityOf(JobSummary job) =>
        new(
            Id: job.Id,
            Endpoint: job.Kind is JobKind.Crawl ? Crawl : Batch,
            CreatedAt: job.StartedAt,
            Target: job.Url?.OriginalString);
}
