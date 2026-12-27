using Crawlstone.Engine.Activity.Queries;

namespace Crawlstone.Engine.Activity;

/// <summary>
/// Reads the request log for the dashboard, a bounded number of records at a time.
/// </summary>
public interface IRequestLogReader
{
    /// <summary>
    /// At most <c>count</c> requests of the filter, the newest first.
    /// A <c>null</c> cursor starts at the newest; <see cref="RequestSlice.NextCursor"/> continues.
    /// </summary>
    Task<RequestSlice> ListAsync(
        RequestFilter filter, string? cursor, int count, CancellationToken cancellationToken);

    /// <summary>
    /// How many requests of the filter are missing from the shown rows, counted up to <c>atMost</c>.
    /// </summary>
    Task<int> CountUnshownAsync(
        RequestFilter filter, ShownRows shown, int atMost, CancellationToken cancellationToken);

    /// <summary>
    /// All API keys by name, to filter the log by.
    /// These are all keys, whoever asks: a host that must not show them lists its own.
    /// </summary>
    Task<IReadOnlyList<LoggedKey>> ListKeysAsync(CancellationToken cancellationToken);
}
