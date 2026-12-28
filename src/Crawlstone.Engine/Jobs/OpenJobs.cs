using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.Results;
using Crawlstone.Engine.Jobs.ValueObjects;
using Marten;

namespace Crawlstone.Engine.Jobs;

public sealed class OpenJobs(IDocumentStore store)
{
    /// <summary>
    /// The running jobs of the caller's key, the oldest first.
    /// Empty for a caller without a key.
    /// </summary>
    public async Task<IReadOnlyList<OpenJob>> ListAsync(Caller caller, CancellationToken cancellationToken)
    {
        if (caller.KeyId is not { } key) return [];

        await using var session = store.QuerySession();
        var jobs = await session
            .Query<Job>()
            .Where(job => job.KeyId == key && job.Status == JobStatus.Running)
            .OrderBy(job => job.Id)
            .ToListAsync(cancellationToken);

        var ids = jobs.Select(job => job.Id);
        var progresses = await session.LoadManyAsync<JobProgress>(cancellationToken, ids);
        var progressOf = progresses.ToDictionary(progress => progress.Id);

        return [.. jobs.Select(job => OpenJobOf(job, progressOf.GetValueOrDefault(job.Id)))];
    }

    private static OpenJob OpenJobOf(Job job, JobProgress? progress) =>
        new(
            Id: job.Id,
            Kind: job.Kind,
            Url: job.Url,
            Request: job.Request,
            Waiting: progress?.Pending ?? 0,
            Active: progress?.Dispatched ?? 0
        );
}
