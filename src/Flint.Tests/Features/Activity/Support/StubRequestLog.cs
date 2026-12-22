using Flint.Features.Activity;

namespace Flint.Tests.Features.Activity.Support;

// A log that holds what a test puts in it, or fails, or keeps the page waiting
public sealed class StubRequestLog : IRequestLogReader
{
    public List<RequestRecord> Records { get; } = [];

    public List<RequestFilter> Asked { get; } = [];

    public Exception? Failure { get; set; }

    public Task? Held { get; set; }

    public int Newer { get; set; }

    public async Task<RequestSlice> ListAsync(
        RequestFilter filter, string? cursor, int count, CancellationToken cancellationToken)
    {
        Asked.Add(filter);
        if (Held is not null) await Held;
        if (Failure is not null) throw Failure;

        return new RequestSlice([.. Records], null);
    }

    public Task<int> CountSinceAsync(
        RequestFilter filter, DateTimeOffset since, int atMost, CancellationToken cancellationToken) =>
        Task.FromResult(Newer);

    public Task<IReadOnlyList<LoggedKey>> ListKeysAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<LoggedKey>>([]);
}
