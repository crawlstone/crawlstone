using JasperFx.Events;
using Marten;

namespace Crawlstone.Engine.Features.Audit;

/// <summary>
/// The events of a feature that belong in the audit log and how each reads. A feature registers its own with
/// `AddAuditSource&lt;T&gt;()`; it is a singleton that Marten needs to start, so it takes no store.
/// </summary>
public interface IAuditSource
{
    // What the page filters by, such as Settings
    string Area { get; }

    IReadOnlyCollection<Type> Events { get; }

    /// <summary>
    /// Runs in the transaction that appends the event, so a failure here fails the change. The session loads what the
    /// sentence needs, such as a key's name.
    /// </summary>
    ValueTask<AuditNote> DescribeAsync(IEvent audited, IQuerySession session, CancellationToken cancellationToken);
}
