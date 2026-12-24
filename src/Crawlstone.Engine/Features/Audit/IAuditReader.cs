namespace Crawlstone.Engine.Features.Audit;

/// <summary>What the audit log page reads.</summary>
public interface IAuditReader
{
    // The areas an entry can have
    IReadOnlyList<string> Areas { get; }

    Task<IReadOnlyList<string>> ListActorsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// The first `count` entries after `after`, the last one of the page before, or from the newest without one.
    /// </summary>
    Task<IReadOnlyList<AuditEntry>> ListAsync(
        AuditFilter filter, AuditEntry? after, int count, CancellationToken cancellationToken);
}
