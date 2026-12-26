using Crawlstone.Engine.Audit;
using Crawlstone.Engine.Audit.Entries;
using Crawlstone.Engine.Proxies.ValueObjects;
using JasperFx.Events;
using Marten;

namespace Crawlstone.Engine.Proxies.Events;

// Of its user and password an entry only says that they changed
/// <summary>
/// Writes an audit entry for every change of a proxy.
/// </summary>
public sealed class ProxiesAuditSource : IAuditSource
{
    public string Area => "Proxies";

    public IReadOnlyCollection<Type> Events { get; } =
    [
        typeof(ProxyAdded),
        typeof(ProxyChanged),
        typeof(ProxyEnabled),
        typeof(ProxyDisabled),
        typeof(ProxyRemoved)
    ];

    public async ValueTask<AuditNote> DescribeAsync(
        IEvent audited, IQuerySession session, CancellationToken cancellationToken)
    {
        if (audited.Data is ProxyAdded added) return AddedNote(added);

        // The other events don't repeat the name: the proxy before this one has it, also after it is gone
        var proxy = await session.Events.AggregateStreamAsync<ProxyEndpoint>(
            audited.StreamId, version: audited.Version - 1, token: cancellationToken);

        return NoteOf(audited.Data, proxy);
    }

    private static AuditNote NoteOf(object data, ProxyEndpoint? proxy)
    {
        var name = proxy?.Name ?? "that is gone";

        return data switch
        {
            ProxyChanged changed => new($"changed the proxy {name}", ChangesOf(proxy, changed)),
            ProxyEnabled => new($"enabled the proxy {name}", []),
            ProxyDisabled => new($"disabled the proxy {name}", []),
            ProxyRemoved => new($"removed the proxy {name}", []),
            _ => throw new ArgumentOutOfRangeException(nameof(data), data.GetType(), null)
        };
    }

    private static AuditNote AddedNote(ProxyAdded added)
    {
        var address = ProxyEndpoint.AddressOf(added.Host, added.Port);
        var changes = new[]
        {
            new AuditChange("Scheme", null, $"{added.Scheme}"),
            new AuditChange("Address", null, address),
            new AuditChange("Country", null, added.Country),
            new AuditChange("Note", null, added.Note)
        };

        return new AuditNote($"added the proxy {added.Label ?? address}", Different(changes));
    }

    private static IReadOnlyList<AuditChange> ChangesOf(ProxyEndpoint? old, ProxyChanged changed)
    {
        var address = ProxyEndpoint.AddressOf(changed.Host, changed.Port);
        var changes = Different(
        [
            new AuditChange("Name", old?.Label, changed.Label),
            new AuditChange("Scheme", $"{old?.Scheme}", $"{changed.Scheme}"),
            new AuditChange("Address", old?.Address, address),
            new AuditChange("Country", old?.Country, changed.Country),
            new AuditChange("Note", old?.Note, changed.Note)
        ]);

        if (old?.User != changed.User) changes.Add(new AuditChange("User", null, null, IsSecret: true));
        if (old?.PasswordProtected != changed.PasswordProtected)
            changes.Add(new AuditChange("Password", null, null, IsSecret: true));

        return changes;
    }

    private static List<AuditChange> Different(IEnumerable<AuditChange> changes) =>
        [.. changes.Where(change => change.Old != change.New)];
}
