using System.Text.Json;
using Flint.Infrastructure.DemoData;
using Marten;

namespace Flint.Features.Jobs.Demo;

/// <summary>
/// Two jobs that run, with the same ids every time. Their progress is dated ahead, so the sweep doesn't end them for a
/// day.
/// </summary>
internal sealed class JobsDemoData(IDocumentStore store, TimeProvider time) : IDemoData
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        DemoJob[] running =
        [
            new(1, JobKind.Crawl, new Uri("https://docs.example/"), 128, 74, now.AddMinutes(-4)),
            new(2, JobKind.Batch, null, 40, 31, now.AddMinutes(-1))
        ];

        await using var session = store.LightweightSession();
        session.Store(running.Select(JobOf).ToArray());
        session.Store(running.Select(ProgressOf).ToArray());
        await session.SaveChangesAsync(cancellationToken);
    }

    private static Job JobOf(DemoJob job) =>
        new()
        {
            Id = IdOf(job),
            Kind = job.Kind,
            Status = JobStatus.Running,
            Url = job.Url,
            Host = job.Url?.Host,
            Request = JsonSerializer.SerializeToElement(new { }),
            ProtectedRequest = "",
            StartedBy = "Price monitor",
            StartedAt = job.StartedAt
        };

    private static JobProgress ProgressOf(DemoJob job) =>
        new()
        {
            Id = IdOf(job),
            Status = JobStatus.Running,
            Discovered = job.Total,
            Pending = job.Total - job.Done,
            Completed = job.Done,
            LastProgressAt = job.StartedAt.AddDays(1)
        };

    private static Guid IdOf(DemoJob job) => new(job.Number, 0x0521, 0x4001, 0x80, 0, 0, 0, 0, 0, 0, 1);

    private sealed record DemoJob(int Number, JobKind Kind, Uri? Url, int Total, int Done, DateTimeOffset StartedAt);
}
