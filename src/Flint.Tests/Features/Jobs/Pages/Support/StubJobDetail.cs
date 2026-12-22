using Flint.Features.Jobs;
using Flint.Features.Jobs.Pages;
using Flint.Infrastructure.Callers;

namespace Flint.Tests.Features.Jobs.Pages.Support;

// Jobs as a test sets them, with failures and waits
public sealed class StubJobDetail : IJobDetail
{
    public Dictionary<Guid, JobDetails> Jobs { get; } = [];

    public List<JobPageRow> Pages { get; } = [];

    public Dictionary<Guid, JobPageContent> Contents { get; } = [];

    public DeliveryList Deliveries { get; set; } = new([], 0, 0);

    public RunAgainPlan Plan { get; set; } = new() { Kind = JobKind.Crawl, Url = new Uri("https://docs.example/") };

    public RunAgainResult Result { get; set; } = new(new Guid("0194e000-0000-7000-8000-000000000009"), null);

    public Exception? Failure { get; set; }

    public Exception? FailureAfterCancel { get; set; }

    public Task? Held { get; set; }

    public Task? HeldRun { get; set; }

    public int Newer { get; set; }

    public List<Guid> Read { get; } = [];

    public List<JobPageState?> Listed { get; } = [];

    public List<(Guid Job, Caller By)> Cancelled { get; } = [];

    public List<Caller> Started { get; } = [];

    public List<Guid> PagesRead { get; } = [];

    public async Task<JobDetails?> ReadAsync(Guid jobId, CancellationToken cancellationToken)
    {
        Read.Add(jobId);
        if (Held is not null) await Held;
        if (Failure is not null) throw Failure;

        return Jobs.GetValueOrDefault(jobId);
    }

    public Task<JobPageSlice> ListPagesAsync(
        Guid jobId, JobPageState? state, int? after, int count, CancellationToken cancellationToken)
    {
        Listed.Add(state);

        return Task.FromResult(new JobPageSlice(
            [.. Pages.Where(page => state is null || page.State == state)], null));
    }

    public Task<int> CountUnshownPagesAsync(
        Guid jobId, JobPageState? state, ShownPages shown, int atMost, CancellationToken cancellationToken) =>
        Task.FromResult(Math.Min(Newer, atMost));

    public Task<IReadOnlyList<JobPageRow>> ReadPagesAsync(
        Guid jobId, IReadOnlyCollection<Guid> pageIds, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<JobPageRow>>([]);

    public Task<JobPageContent?> ReadPageAsync(Guid jobId, Guid pageId, CancellationToken cancellationToken)
    {
        PagesRead.Add(pageId);
        return Task.FromResult(Contents.GetValueOrDefault(pageId));
    }

    public Task<DeliveryList> ListDeliveriesAsync(Guid jobId, CancellationToken cancellationToken) =>
        Task.FromResult(Deliveries);

    public Task<JobStatus?> CancelAsync(Guid jobId, Caller caller, CancellationToken cancellationToken)
    {
        Cancelled.Add((jobId, caller));
        Jobs[jobId] = Jobs[jobId] with { Status = JobStatus.Cancelled };
        Failure = FailureAfterCancel;

        return Task.FromResult<JobStatus?>(JobStatus.Cancelled);
    }

    public Task<RunAgainPlan> PlanRunAgainAsync(Guid jobId, CancellationToken cancellationToken) =>
        Task.FromResult(Plan);

    public async Task<RunAgainResult> RunAgainAsync(Guid jobId, Caller caller, CancellationToken cancellationToken)
    {
        Started.Add(caller);
        if (HeldRun is not null) await HeldRun;

        return Result;
    }
}
