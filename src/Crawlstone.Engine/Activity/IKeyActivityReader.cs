using Crawlstone.Engine.Activity.Summary;

namespace Crawlstone.Engine.Activity;

/// <summary>
/// Counts the requests of some API keys, for a host whose users each see their own.
/// </summary>
public interface IKeyActivityReader
{
    /// <summary>
    /// The requests these keys made in the last 24 hours, counted now; an empty set made none.
    /// </summary>
    Task<ActivitySummary> GetSummaryAsync(IReadOnlyCollection<Guid> keyIds, CancellationToken cancellationToken);
}
