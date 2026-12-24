namespace Crawlstone.Engine.Features.Activity;

/// <summary>Reads the request log for the dashboard, a bounded number of records at a time.</summary>
public interface IRequestLogReader
{
    Task<RequestSlice> ListAsync(
        RequestFilter filter, string? cursor, int count, CancellationToken cancellationToken);

    /// <summary>How many rows of the filter would join those shown, counted up to `atMost`.</summary>
    Task<int> CountUnshownAsync(
        RequestFilter filter, ShownRows shown, int atMost, CancellationToken cancellationToken);

    Task<IReadOnlyList<LoggedKey>> ListKeysAsync(CancellationToken cancellationToken);
}
