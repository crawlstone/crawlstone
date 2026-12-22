using Flint.Features.Jobs.Events;
using Marten;
using Marten.Patching;
using Wolverine.Marten;

namespace Flint.Features.Jobs.Running;

/// <summary>
/// One transaction on one job, under its lock. Every page that moves, every count and the end of a job go through it,
/// so the counts match the pages and exactly one change sees the last page end.
/// </summary>
public sealed class JobChange(
    IDocumentSession session, MartenOutbox outbox, JobProgress progress, JobsOptions options)
{
    // As this change leaves them, which no query sees before it is saved
    private readonly Dictionary<Guid, JobPage> _pages = [];

    public required DateTimeOffset Now { get; init; }

    public JobProgress Progress { get; private set; } = progress;

    public Guid JobId => Progress.Id;

    public IReadOnlyCollection<JobPage> Pages => _pages.Values;

    /// <summary>A page the job didn't know, with its state.</summary>
    public void Add(JobPage page)
    {
        _pages.Add(page.Id, page);
        Progress = Progress.WithNew(page.State);
    }

    /// <summary>The page as it is now, on its way from the state it still has to another one.</summary>
    public void Move(JobPage page, JobPageState state)
    {
        Progress = Progress.Moved(page.State, state);

        _pages[page.Id] = page with
        {
            State = state
        };
    }

    /// <summary>The page as it is now, where it is.</summary>
    public void Replace(JobPage page) => _pages[page.Id] = page;

    /// <summary>Where the start of a crawl led to.</summary>
    public void Land(Uri url) =>
        Progress = Progress with
        {
            LandedAt = url
        };

    /// <summary>Sends pages on their way while the window has room, and ends the job once none is left.</summary>
    public async Task AdvanceAsync(int? concurrency, CancellationToken cancellationToken)
    {
        var room = options.WindowOf(concurrency) - Progress.Dispatched;
        var next = room > 0 && Progress.Pending > 0
            ? await FindPendingAsync(room, cancellationToken)
            : [];

        foreach (var page in next)
        {
            Move(page, JobPageState.Dispatched);
            await SendAsync(page);
        }

        if (Progress.IsDone) Complete();
    }

    /// <summary>Sends a page that is `Dispatched`, also when it was sent before.</summary>
    public ValueTask SendAsync(JobPage page) => outbox.PublishAsync(new ScrapeJobPage(JobId, page.Id));

    /// <summary>Gives up the job for a reason that holds for all of its pages.</summary>
    public void Fail(string reason)
    {
        CancelOpenPages();

        End(JobStatus.Failed, new JobFailed(
            Reason: reason,
            Total: Progress.Total,
            Completed: Progress.Completed,
            Failed: Progress.Failed,
            ExpiresAt: ExpiresAt));
    }

    public void Cancel(string by)
    {
        CancelOpenPages();

        End(JobStatus.Cancelled, new JobCancelled(
            By: by,
            Total: Progress.Total,
            Completed: Progress.Completed,
            Failed: Progress.Failed,
            ExpiresAt: ExpiresAt));
    }

    internal async Task SaveAsync(CancellationToken cancellationToken)
    {
        Progress = Progress with
        {
            LastProgressAt = Now
        };

        session.Store(Progress);
        session.StoreObjects(_pages.Values);
        await session.SaveChangesAsync(cancellationToken);
    }

    private DateTimeOffset ExpiresAt => Now.AddHours(options.RetentionHours);

    // A page that failed comes back after all that weren't tried yet
    private async Task<IReadOnlyList<JobPage>> FindPendingAsync(int count, CancellationToken cancellationToken)
    {
        var stored = await session
            .Query<JobPage>()
            .Where(page => page.JobId == JobId && page.State == JobPageState.Pending)
            .OrderBy(page => page.Attempts)
            .ThenBy(page => page.Ordinal)
            .Take(count)
            .ToListAsync(cancellationToken);

        return
        [
            .. _pages.Values
                .Where(page => page.State is JobPageState.Pending)
                .Concat(stored.Where(page => !_pages.ContainsKey(page.Id)))
                .OrderBy(page => page.Attempts)
                .ThenBy(page => page.Ordinal)
                .Take(count)
        ];
    }

    // The pages of this change are saved after it, as they are here
    private void CancelOpenPages()
    {
        session
            .Patch<JobPage>(page =>
                page.JobId == JobId
                && (page.State == JobPageState.Pending || page.State == JobPageState.Dispatched))
            .Set(page => page.State, JobPageState.Cancelled);

        Progress = Progress.WithoutOpenPages();
    }

    private void Complete() =>
        End(JobStatus.Completed, new JobCompleted(
            Total: Progress.Total,
            Completed: Progress.Completed,
            Failed: Progress.Failed,
            ExpiresAt: ExpiresAt));

    private void End(JobStatus status, object ended)
    {
        session.Events.Append(JobId, ended);

        Progress = Progress with
        {
            Status = status,
            PagesExpireAt = ExpiresAt
        };
    }
}
