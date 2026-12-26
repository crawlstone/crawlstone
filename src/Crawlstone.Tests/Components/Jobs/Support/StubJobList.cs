using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Jobs.Views;

namespace Crawlstone.Tests.Components.Jobs.Support;

// A list that holds what a test puts in it, or fails, or keeps the page waiting
public sealed class StubJobList : IJobList
{
    public List<JobRow> Rows { get; } = [];

    public List<JobKey> Keys { get; } = [];

    public List<JobRowFilter> Asked { get; } = [];

    public List<JobRowFilter> Counted { get; } = [];

    public Exception? Failure { get; set; }

    public Task? Held { get; set; }

    public int Newer { get; set; }

    public async Task<JobRowSlice> ListAsync(
        JobRowFilter filter, string? cursor, int count, CancellationToken cancellationToken)
    {
        Asked.Add(filter);
        if (Held is not null) await Held;
        if (Failure is not null) throw Failure;

        return new JobRowSlice([.. Rows], null);
    }

    public Task<int> CountUnshownAsync(
        JobRowFilter filter, ShownJobs shown, int atMost, CancellationToken cancellationToken)
    {
        Counted.Add(filter);

        return Task.FromResult(Math.Min(Newer, atMost));
    }

    public Task<IReadOnlyList<JobKey>> ListKeysAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<JobKey>>(Keys);

    public Task<IReadOnlyList<JobRow>> ReadAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<JobRow>>([.. Rows.Where(row => ids.Contains(row.Id))]);
}
