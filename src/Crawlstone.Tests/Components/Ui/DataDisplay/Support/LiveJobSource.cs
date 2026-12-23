using System.Globalization;
using Crawlstone.Components.Ui.DataDisplay;

namespace Crawlstone.Tests.Components.Ui.DataDisplay.Support;

// A keyset source in memory whose rows a test changes, and the read by id that a live table refreshes them with
public sealed class LiveJobSource(IReadOnlyList<LiveJob> jobs)
{
    public const string Running = "running";

    public const string Done = "done";

    private readonly List<LiveJob> _jobs = [.. jobs];

    private readonly TaskCompletionSource _firstRead = new(TaskCreationOptions.RunContinuationsAsynchronously);

    // Set once rows were asked for by id
    public Task FirstRead => _firstRead.Task;

    // The ids of every read by id, one list per call
    public List<IReadOnlyList<Guid>> Reads { get; } = [];

    public List<DataTableRequest> Requests { get; } = [];

    public List<CancellationToken> ReadTokens { get; } = [];

    // Only rows in this state are listed, as a filtered list does; a read by id returns them whatever their state
    public string? Listed { get; set; }

    // Every read by id waits for this gate while it is set, and answers with the rows as they were when it was asked
    public TaskCompletionSource? ReadGate { get; set; }

    // Every page waits for this gate while it is set, and answers with the rows as they were when it was asked
    public TaskCompletionSource? PageGate { get; set; }

    public bool ReadFails { get; set; }

    public int Newer { get; set; }

    public RowRefresh<LiveJob> Refresh => new(job => job.Id, ReadAsync);

    public void Finish(int index) => Move(index, Done);

    public void Move(int index, string state) => _jobs[index] = _jobs[index] with { State = state };

    public void Delete(int index) => _jobs.RemoveAt(index);

    // Joins rows at the end, where their hosts sort
    public void Append(int count) => _jobs.AddRange(RunningJobs(_jobs.Count + count).Skip(_jobs.Count));

    public Task<int> CountAsync(CancellationToken ct) => Task.FromResult(_jobs.Count);

    public async ValueTask<DataTablePage<LiveJob>> ProvideAsync(DataTableRequest request, CancellationToken ct)
    {
        Requests.Add(request);

        // The cursor is the last row's host, which a row that leaves the filter does not shift
        var listed = _jobs
            .Where(job => Listed is null || job.State == Listed)
            .Where(job => request.Cursor is null || string.CompareOrdinal(job.Host, request.Cursor) > 0)
            .ToList();
        var page = listed
            .Take(request.Count)
            .ToList();
        var next = listed.Count > page.Count
            ? page[^1].Host
            : null;

        if (PageGate is { } gate) await gate.Task;

        return new DataTablePage<LiveJob>(page, next, EndCursor: page is [.., var last] ? last.Host : null);
    }

    private async Task<IReadOnlyList<LiveJob>> ReadAsync(IReadOnlyList<Guid> ids, CancellationToken ct)
    {
        // Before the read is told of, since the test may take the gate away for the next one then
        var gate = ReadGate;
        Reads.Add(ids);
        ReadTokens.Add(ct);
        _firstRead.TrySetResult();
        IReadOnlyList<LiveJob> found = [.. _jobs.Where(job => ids.Contains(job.Id))];

        if (gate is not null) await gate.Task;
        if (ReadFails) throw new InvalidOperationException("The database is away.");

        return found;
    }

    public static IReadOnlyList<LiveJob> RunningJobs(int count) =>
    [
        .. Enumerable
            .Range(0, count)
            .Select(number => new LiveJob(
                Guid.CreateVersion7(DateTimeOffset.UnixEpoch.AddSeconds(number)),
                string.Create(CultureInfo.InvariantCulture, $"site-{number:D5}.example"),
                Running))
    ];
}
