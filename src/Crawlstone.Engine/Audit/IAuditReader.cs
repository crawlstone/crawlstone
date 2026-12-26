using Crawlstone.Engine.Audit.Entries;

namespace Crawlstone.Engine.Audit;

/// <summary>
/// What the audit log page reads.
/// </summary>
public interface IAuditReader
{
    /// <summary>
    /// The areas an entry can have.
    /// </summary>
    IReadOnlyList<string> Areas { get; }

    /// <summary>
    /// Lists the actors in the log by name, at most 200; entries that name nobody count as <c>Crawlstone</c>.
    /// </summary>
    Task<IReadOnlyList<string>> ListActorsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Lists at most <c>count</c> entries of the filter, the newest first, never more than 200.
    /// They start behind <c>after</c>, the last entry of the page before, or at the newest when it is <c>null</c>.
    /// </summary>
    Task<IReadOnlyList<AuditEntry>> ListAsync(
        AuditFilter filter, AuditEntry? after, int count, CancellationToken cancellationToken);
}
