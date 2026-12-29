using Crawlstone.Engine.Activity;
using Crawlstone.Engine.Activity.Summary;

namespace Crawlstone.Tests.Components.Activity.Support;

public sealed class StubActivity : IActivityReader
{
    public ActivitySummary Summary { get; set; } = new([], null, []);

    public IReadOnlyList<RunningJob> Jobs { get; set; } = [];

    public IReadOnlyList<ActivityNotice> Notices { get; set; } = [];

    public Exception? Failure { get; set; }

    // What the next reads of the jobs fail with, one each
    public Queue<Exception> NextJobFailures { get; } = [];

    public Task? Held { get; set; }

    public int SummaryReads { get; private set; }

    public async Task<ActivitySummary> GetSummaryAsync(CancellationToken cancellationToken)
    {
        SummaryReads++;
        if (Held is not null) await Held;
        if (Failure is not null) throw Failure;

        return Summary;
    }

    public Task<IReadOnlyList<RunningJob>> ListRunningJobsAsync(CancellationToken cancellationToken) =>
        NextJobFailures.TryDequeue(out var failure)
            ? Task.FromException<IReadOnlyList<RunningJob>>(failure)
            : Task.FromResult(Jobs);

    public Task<IReadOnlyList<ActivityNotice>> ListNoticesAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Notices);
}
