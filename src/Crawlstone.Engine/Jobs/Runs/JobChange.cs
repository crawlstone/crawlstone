using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Jobs.Events;
using Crawlstone.Engine.Jobs.Options;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Jobs.Webhooks;
using Marten;
using Marten.Patching;
using Wolverine.Marten;

namespace Crawlstone.Engine.Jobs.Runs;

// Page moves, counts and the job's end all go through here, so exactly one change sees the last page end
/// <summary>
/// One transaction on one job, under its lock.
/// Every page move, count and end of a job goes through it, so that the counts always match the pages.
/// </summary>
public sealed class JobChange(
    IDocumentSession session, MartenOutbox outbox, JobProgress progress, JobsOptions options, Ids ids)
{
    // As this change leaves them, which no query sees before it is saved
    private readonly Dictionary<Guid, JobPage> _pages = [];

    private readonly List<WebhookDelivery> _deliveries = [];

    private bool _dropsDeliveries;

    public required DateTimeOffset Now { get; init; }

    public JobProgress Progress { get; private set; } = progress;

    public Guid JobId => Progress.Id;

    public IReadOnlyCollection<JobPage> Pages => _pages.Values;

    /// <summary>
    /// Whether it leaves something to do for whoever delivers the job's events.
    /// </summary>
    public bool CallsSender => _dropsDeliveries || _deliveries.Count > 0;

    /// <summary>
    /// Has the webhook told of the job's events from now on, the start first.
    /// </summary>
    public void ReportTo(JobWebhook webhook, JobFacade facade)
    {
        Progress = Progress with
        {
            WebhookEvents = [.. webhook.Events.Distinct()],
            TellsOfCancel = facade is JobFacade.Compat
        };

        var lane = new WebhookLane
        {
            Id = JobId
        };

        session.Store(lane);
        Tell(WebhookEvent.Started);
    }

    /// <summary>
    /// Adds a page the job did not know, counted in its state.
    /// </summary>
    public void Add(JobPage page)
    {
        _pages.Add(page.Id, page);
        Progress = Progress.WithNew(page.State);
    }

    /// <summary>
    /// Adds a page the job knows of and never asks for.
    /// </summary>
    public void AddUnasked(JobPage page, PageOmission omission)
    {
        Add(page with
        {
            State = JobPageState.Skipped,
            Error = omission.Message,
            ErrorCode = omission.Code
        });

        Progress = Progress with
        {
            Unasked = Progress.Unasked + 1
        };
    }

    /// <summary>
    /// Moves a page from the state it has to another one.
    /// A completed page gets the next place among the completed ones.
    /// </summary>
    /// <param name="page">The page with its old state.</param>
    /// <param name="state">The state it moves to.</param>
    public void Move(JobPage page, JobPageState state)
    {
        Progress = Progress.Moved(page.State, state);

        // The lock ends after the commit, so whoever sees a place sees all before it
        _pages[page.Id] = page with
        {
            State = state,
            Place = state is JobPageState.Completed ? Progress.Completed : null
        };

        if (state is JobPageState.Completed or JobPageState.Failed) Tell(WebhookEvent.Page, page.Id);
    }

    /// <summary>
    /// Changes a page without moving it to another state.
    /// </summary>
    public void Replace(JobPage page) => _pages[page.Id] = page;

    /// <summary>
    /// For a page that was completed without the job's actions, as it is on another site.
    /// </summary>
    public void CountWithoutActions() =>
        Progress = Progress with
        {
            WithoutActions = Progress.WithoutActions + 1
        };

    /// <summary>
    /// Where the start of a crawl led to.
    /// </summary>
    public void Land(Uri url) =>
        Progress = Progress with
        {
            LandedAt = url
        };

    /// <summary>
    /// Sends pages on their way while the window has room, and ends the job once none is left.
    /// One that was refused sends none, and is cancelled instead.
    /// </summary>
    public async Task AdvanceAsync(int? concurrency, CancellationToken cancellationToken)
    {
        if (Progress.RefusedBy is { } by)
        {
            if (Progress.Dispatched == 0) CancelRefused(by);
            return;
        }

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

    /// <summary>
    /// Sends a page that is <c>Dispatched</c>, also when it was sent before.
    /// </summary>
    public ValueTask SendAsync(JobPage page) => outbox.PublishAsync(new ScrapeJobPage(JobId, page.Id));

    /// <summary>
    /// Gives up the job for a reason that holds for all of its pages.
    /// </summary>
    public void Fail(string reason)
    {
        CancelOpenPages();

        End(JobStatus.Failed, new JobFailed(
            Reason: reason,
            Total: Progress.Total,
            Completed: Progress.Completed,
            Failed: Progress.Failed,
            ExpiresAt: ExpiresAt,
            WithoutActions: Progress.WithoutActions));

        Tell(WebhookEvent.Failed);
    }

    /// <summary>
    /// Cancels the job and gives up its waiting webhook events; only a Firecrawl job's webhook hears of the cancel.
    /// Hold the lock of the job's webhook lane too, taken after the job's lock.
    /// </summary>
    public void Cancel(string by)
    {
        EndCancelled(by);
        if (Progress.WebhookEvents.Count > 0) DropDeliveries();
        if (Progress.TellsOfCancel) Tell(WebhookEvent.Completed);
    }

    /// <summary>
    /// Sends no further page on its way. The job is cancelled once those under way have ended, as they may be paid for.
    /// </summary>
    public void Refuse(string by) =>
        Progress = Progress with
        {
            RefusedBy = Progress.RefusedBy ?? by
        };

    // Nobody asked for silence, so the webhook still hears of the pages
    private void CancelRefused(string by)
    {
        session.LastModifiedBy = by;
        EndCancelled(by);
        if (Progress.TellsOfCancel) Tell(WebhookEvent.Completed);
    }

    private void EndCancelled(string by)
    {
        CancelOpenPages();

        End(JobStatus.Cancelled, new JobCancelled(
            By: by,
            Total: Progress.Total,
            Completed: Progress.Completed,
            Failed: Progress.Failed,
            ExpiresAt: ExpiresAt,
            WithoutActions: Progress.WithoutActions));
    }

    // What is on its way still gets its answer
    private void DropDeliveries()
    {
        _dropsDeliveries = true;

        session
            .Patch<WebhookLane>(JobId)
            .Set(lane => lane.IsCancelled, true)
            .Set(lane => lane.RestsUntil, null);
    }

    internal async Task SaveAsync(CancellationToken cancellationToken)
    {
        Progress = Progress with
        {
            LastProgressAt = Now
        };

        session.Store(Progress);
        session.StoreObjects(_pages.Values);
        session.Store<WebhookDelivery>(_deliveries);
        await session.SaveChangesAsync(cancellationToken);
    }

    private void Tell(WebhookEvent webhookEvent, Guid? pageId = null)
    {
        if (!Progress.WebhookEvents.Contains(webhookEvent)) return;

        Progress = Progress with
        {
            WebhookCount = Progress.WebhookCount + 1
        };

        _deliveries.Add(new WebhookDelivery
        {
            Id = ids.New(),
            JobId = JobId,
            Number = Progress.WebhookCount,
            Event = webhookEvent,
            PageId = pageId,
            CreatedAt = Now,
            DueAt = Now,
            Total = Progress.Total,
            Completed = Progress.Completed,
            Failed = Progress.Failed
        });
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

        foreach (var page in _pages.Values.Where(IsOpen).ToList())
        {
            _pages[page.Id] = page with
            {
                State = JobPageState.Cancelled
            };
        }

        Progress = Progress.WithoutOpenPages();
    }

    private static bool IsOpen(JobPage page) => page.State is JobPageState.Pending or JobPageState.Dispatched;

    private void Complete()
    {
        End(JobStatus.Completed, new JobCompleted(
            Total: Progress.Total,
            Completed: Progress.Completed,
            Failed: Progress.Failed,
            ExpiresAt: ExpiresAt,
            WithoutActions: Progress.WithoutActions));

        Tell(WebhookEvent.Completed);
    }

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
