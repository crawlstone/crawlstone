namespace Flint.Features.Activity;

/// <summary>Reads the request log for the dashboard, a bounded number of records at a time.</summary>
public interface IRequestLogReader
{
    Task<RequestSlice> ListAsync(
        RequestFilter filter, string? cursor, int count, CancellationToken cancellationToken);

    /// <summary>How many requests of the filter began after that moment, counted up to `atMost`.</summary>
    Task<int> CountSinceAsync(
        RequestFilter filter, DateTimeOffset since, int atMost, CancellationToken cancellationToken);

    Task<IReadOnlyList<LoggedKey>> ListKeysAsync(CancellationToken cancellationToken);
}
