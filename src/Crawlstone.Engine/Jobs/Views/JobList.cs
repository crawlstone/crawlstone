using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Jobs.Views;
using Marten;

namespace Crawlstone.Engine.Jobs.Views;

// Keyset over the id, which is in order of the start and never changes
internal sealed class JobList(IDocumentStore store, ApiKeyAdministration keys) : IJobList
{
    public async Task<JobRowSlice> ListAsync(
        JobRowFilter filter, string? cursor, int count, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var jobs = Matching(session.Query<Job>(), filter);
        int? total = cursor is null
            ? await jobs.CountAsync(cancellationToken)
            : null;

        if (ListRules.IdOf(cursor) is { } after) jobs = jobs.Where(job => job.Id.CompareTo(after) < 0);

        var found = await jobs
            .OrderByDescending(job => job.Id)
            .Take(count + 1)
            .ToListAsync(cancellationToken);

        var shown = found
            .Take(count)
            .ToList();
        var rows = await RowsOfAsync(shown, cancellationToken);
        var next = found.Count > count
            ? ListRules.CursorOf(shown[^1].Id)
            : null;

        return new JobRowSlice(rows, next, total);
    }

    public async Task<int> CountUnshownAsync(
        JobRowFilter filter, ShownJobs shown, int atMost, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var jobs = Matching(session.Query<Job>(), filter);
        var ids = shown.Ids.ToArray();

        if (shown.From is { } from) jobs = jobs.Where(job => job.Id.CompareTo(from) > 0);

        var unshown = await jobs
            .Where(job => !ids.Contains(job.Id))
            .Select(job => job.Id)
            .Take(atMost)
            .ToListAsync(cancellationToken);

        return unshown.Count;
    }

    public async Task<IReadOnlyList<JobKey>> ListKeysAsync(CancellationToken cancellationToken)
    {
        var overviews = await keys.ListAsync(cancellationToken);

        return
        [
            .. overviews
                .Select(overview => new JobKey(overview.Key.Id, overview.Key.Name))
                .OrderBy(key => key.Name, StringComparer.CurrentCultureIgnoreCase)
        ];
    }

    public async Task<IReadOnlyList<JobRow>> ReadAsync(
        IReadOnlyList<Guid> ids, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var jobs = await session.LoadManyAsync<Job>(cancellationToken, ids);
        var rows = await RowsOfAsync(jobs, cancellationToken);
        var rowOf = rows.ToDictionary(row => row.Id);

        return
        [
            .. ids
                .Where(rowOf.ContainsKey)
                .Select(id => rowOf[id])
        ];
    }

    private static IQueryable<Job> Matching(IQueryable<Job> jobs, JobRowFilter filter)
    {
        if (filter.Status is { } status) jobs = jobs.Where(job => job.Status == status);
        if (filter.Kind is { } kind) jobs = jobs.Where(job => job.Kind == kind);
        if (filter.KeyId is { } key) jobs = jobs.Where(job => job.KeyId == key);
        if (filter.KeyIds is { } keyIds)
        {
            var owners = keyIds.ToArray();
            jobs = jobs.Where(job => job.KeyId!.Value.IsOneOf(owners));
        }

        return jobs;
    }

    // Only a job that runs is counted in `JobProgress`, an ended one carries its last counts itself
    private async Task<IReadOnlyList<JobRow>> RowsOfAsync(
        IReadOnlyList<Job> jobs, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var running = jobs
            .Where(job => job.Status is JobStatus.Running)
            .Select(job => job.Id);
        var progresses = await session.LoadManyAsync<JobProgress>(cancellationToken, running);
        var progressOf = progresses.ToDictionary(progress => progress.Id);

        return [.. jobs.Select(job => RowOf(job, progressOf.GetValueOrDefault(job.Id)))];
    }

    // Of several the row says how many, its page says which
    private static string? WarningOf(IReadOnlyList<string> warnings) =>
        warnings switch
        {
            [] => null,
            [var only] => only,
            _ => $"{warnings.Count} warnings, see the job"
        };

    private static JobRow RowOf(Job job, JobProgress? progress)
    {
        var summary = JobReader.SummaryOf(job, progress);

        return new JobRow(
            Id: job.Id,
            Kind: job.Kind,
            Status: job.Status,
            Url: job.Url,
            Host: job.Host,
            Total: summary.Total,
            Done: summary.Completed + summary.Failed,
            Failed: summary.Failed,
            StartedAt: job.StartedAt,
            FinishedAt: job.FinishedAt,
            ExpiresAt: job.ExpiresAt,
            StartedBy: job.StartedBy,
            Warning: WarningOf(summary.Warnings));
    }
}
