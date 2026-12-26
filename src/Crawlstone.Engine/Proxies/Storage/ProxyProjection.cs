using Crawlstone.Engine.Proxies.Events;
using Crawlstone.Engine.Proxies.ValueObjects;
using JasperFx.Events;
using Marten.Events.Aggregation;

namespace Crawlstone.Engine.Proxies.Storage;

public sealed class ProxyProjection : SingleStreamProjection<ProxyEndpoint, Guid>
{
    public ProxyProjection()
    {
        IncludeType<ProxyAdded>();
        IncludeType<ProxyChanged>();
        IncludeType<ProxyEnabled>();
        IncludeType<ProxyDisabled>();
        IncludeType<ProxyRemoved>();
    }

    public override ProxyEndpoint? Evolve(ProxyEndpoint? snapshot, Guid id, IEvent e) =>
        e.Data switch
        {
            ProxyAdded added => New(id, added, e),
            ProxyChanged changed => Changed(snapshot!, changed),
            ProxyEnabled => Switched(snapshot!, isEnabled: true),
            ProxyDisabled => Switched(snapshot!, isEnabled: false),
            ProxyRemoved => null,
            _ => snapshot
        };

    private static ProxyEndpoint New(Guid id, ProxyAdded added, IEvent e) =>
        new(
            Id: id,
            Label: added.Label,
            Scheme: added.Scheme,
            Host: added.Host,
            Port: added.Port,
            User: added.User,
            PasswordProtected: added.PasswordProtected,
            Country: added.Country,
            Note: added.Note,
            Enabled: true,
            AddedAt: e.Timestamp);

    private static ProxyEndpoint Changed(ProxyEndpoint proxy, ProxyChanged changed) =>
        proxy with
        {
            Label = changed.Label,
            Scheme = changed.Scheme,
            Host = changed.Host,
            Port = changed.Port,
            User = changed.User,
            PasswordProtected = changed.PasswordProtected,
            Country = changed.Country,
            Note = changed.Note
        };

    private static ProxyEndpoint Switched(ProxyEndpoint proxy, bool isEnabled) =>
        proxy with
        {
            Enabled = isEnabled
        };
}
