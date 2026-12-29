using Crawlstone.Engine.Activity.Summary;

namespace Crawlstone.Engine.Activity;

/// <summary>
/// Counts what API keys used, from the request log.
/// </summary>
public interface IKeyUsageReader
{
    /// <summary>
    /// The use of one key by calendar month, the oldest first; a month without a request is missing.
    /// It goes back as far as the log is kept, so its first month may be a part, and it can be a minute old.
    /// Fails with <c>unavailable</c> when counting takes too long.
    /// </summary>
    Task<IReadOnlyList<MonthlyUsage>> ListMonthsAsync(Guid keyId, CancellationToken cancellationToken);
}
