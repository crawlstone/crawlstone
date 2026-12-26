using Crawlstone.Engine.Audit.Entries;
using JasperFx.Events;
using Marten;

namespace Crawlstone.Engine.Audit;

/// <summary>
/// The events of a feature that belong in the audit log and how each reads.
/// A feature registers its own with <c>AddAuditSource&lt;T&gt;()</c>.
/// It is a singleton that Marten needs to start, so it must not take a store.
/// </summary>
public interface IAuditSource
{
    /// <summary>
    /// The area of its entries, which the page filters by, such as <c>Settings</c>.
    /// </summary>
    string Area { get; }

    /// <summary>
    /// The event types that get an audit entry.
    /// </summary>
    IReadOnlyCollection<Type> Events { get; }

    /// <summary>
    /// Describes an event; it runs in the transaction that appends it, so a failure fails the change.
    /// The session loads what the sentence needs, such as a key's name.
    /// </summary>
    ValueTask<AuditNote> DescribeAsync(IEvent audited, IQuerySession session, CancellationToken cancellationToken);
}
