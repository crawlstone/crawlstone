using Crawlstone.Engine.Infrastructure.Security.Callers;

namespace Crawlstone.Engine.Firecrawl.Account;

/// <summary>
/// Reads what a key asked for lately.
/// </summary>
public interface ICompatActivityReader
{
    /// <summary>
    /// The scrapes, searches, maps and jobs of the caller's key, the newest first.
    /// </summary>
    Task<CompatActivities> ListAsync(
        CompatActivityFilter filter, Caller caller, CancellationToken cancellationToken);
}
