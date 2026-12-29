using Crawlstone.Engine.Jobs.Events;
using Crawlstone.Engine.Jobs.ValueObjects;
using JasperFx.Events;
using Marten.Events.Aggregation;

namespace Crawlstone.Engine.Jobs.Projections;

public sealed class JobProjection : SingleStreamProjection<Job, Guid>
{
    public JobProjection()
    {
        IncludeType<JobStarted>();
        IncludeType<JobCompleted>();
        IncludeType<JobFailed>();
        IncludeType<JobCancelled>();
    }

    public override Job? Evolve(Job? snapshot, Guid id, IEvent e) =>
        e.Data switch
        {
            JobStarted started => New(id, started, e),

            JobCompleted completed => snapshot! with
            {
                Status = JobStatus.Completed,
                FinishedAt = e.Timestamp,
                ExpiresAt = completed.ExpiresAt,
                Total = completed.Total,
                Completed = completed.Completed,
                Failed = completed.Failed,
                WithoutActions = completed.WithoutActions
            },

            JobFailed failed => snapshot! with
            {
                Status = JobStatus.Failed,
                Error = failed.Reason,
                FinishedAt = e.Timestamp,
                ExpiresAt = failed.ExpiresAt,
                Total = failed.Total,
                Completed = failed.Completed,
                Failed = failed.Failed,
                WithoutActions = failed.WithoutActions
            },

            JobCancelled cancelled => snapshot! with
            {
                Status = JobStatus.Cancelled,
                FinishedAt = e.Timestamp,
                ExpiresAt = cancelled.ExpiresAt,
                Total = cancelled.Total,
                Completed = cancelled.Completed,
                Failed = cancelled.Failed,
                WithoutActions = cancelled.WithoutActions
            },

            _ => snapshot
        };

    private static Job New(Guid id, JobStarted started, IEvent e) =>
        new()
        {
            Id = id,
            Kind = started.Kind,
            Url = started.Url,
            Host = started.Host,
            Request = started.Request,
            ProtectedRequest = started.ProtectedRequest,
            KeyId = started.KeyId,
            Facade = started.Facade,
            Warnings = started.Warnings,
            StartedBy = e.UserName,
            StartedAt = e.Timestamp
        };
}
