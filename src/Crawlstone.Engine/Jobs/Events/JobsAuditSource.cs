using Crawlstone.Engine.Audit;
using Crawlstone.Engine.Audit.Entries;
using Crawlstone.Engine.Jobs.Events;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.ValueObjects;
using JasperFx.Events;
using Marten;

namespace Crawlstone.Engine.Jobs.Events;

/// <summary>
/// Describes the starts and ends of jobs for the audit log.
/// </summary>
public sealed class JobsAuditSource : IAuditSource
{
    public string Area => "Jobs";

    public IReadOnlyCollection<Type> Events { get; } =
    [
        typeof(JobStarted),
        typeof(JobCompleted),
        typeof(JobFailed),
        typeof(JobCancelled)
    ];

    public async ValueTask<AuditNote> DescribeAsync(
        IEvent audited, IQuerySession session, CancellationToken cancellationToken)
    {
        if (audited.Data is JobStarted started) return new AuditNote($"started {NameOf(started)}", []);

        // The start is the first event of the stream, and this session may not have saved it yet
        var job = await session.LoadAsync<Job>(audited.StreamId, cancellationToken);
        var name = job is null
            ? "a job"
            : NameOf(job.Kind, job.Host);

        return NoteOf(audited.Data, name);
    }

    private static AuditNote NoteOf(object data, string name) =>
        data switch
        {
            JobCompleted completed => new($"finished {name}", CountsOf(completed.Total, completed.Completed)),
            JobFailed failed => new($"gave up {name}: {failed.Reason}", []),
            JobCancelled cancelled => new($"cancelled {name}", CountsOf(cancelled.Total, cancelled.Completed)),
            _ => throw new ArgumentOutOfRangeException(nameof(data), data.GetType(), null)
        };

    private static AuditChange[] CountsOf(int total, int completed) =>
        [new AuditChange("Pages", null, $"{completed} of {total}")];

    private static string NameOf(JobStarted started) => NameOf(started.Kind, started.Host);

    private static string NameOf(JobKind kind, string? host)
    {
        var job = kind is JobKind.Crawl
            ? "a crawl"
            : "a batch scrape";

        return host is null
            ? job
            : $"{job} of {host}";
    }
}
