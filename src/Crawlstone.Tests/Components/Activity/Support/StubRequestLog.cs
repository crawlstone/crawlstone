using Crawlstone.Engine.Activity;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Activity.Queries;

namespace Crawlstone.Tests.Components.Activity.Support;

// A log that holds what a test puts in it, or fails, or keeps the page waiting
public sealed class StubRequestLog : IRequestLogReader
{
    public List<RequestRecord> Records { get; } = [];

    public List<RequestFilter> Asked { get; } = [];

    public List<RequestFilter> Counted { get; } = [];

    public Exception? Failure { get; set; }

    public Task? Held { get; set; }

    public Task? HeldCount { get; set; }

    public Task? HeldKeys { get; set; }

    public int Newer { get; set; }

    public async Task<RequestSlice> ListAsync(
        RequestFilter filter, string? cursor, int count, CancellationToken cancellationToken)
    {
        Asked.Add(filter);
        if (Held is not null) await Held;
        if (Failure is not null) throw Failure;

        return new RequestSlice([.. Records], null);
    }

    public async Task<int> CountUnshownAsync(
        RequestFilter filter, ShownRows shown, int atMost, CancellationToken cancellationToken)
    {
        Counted.Add(filter);
        if (HeldCount is not null) await HeldCount;

        return Math.Min(Newer, atMost);
    }

    public async Task<IReadOnlyList<LoggedKey>> ListKeysAsync(CancellationToken cancellationToken)
    {
        if (HeldKeys is not null) await HeldKeys;

        return [];
    }
}
