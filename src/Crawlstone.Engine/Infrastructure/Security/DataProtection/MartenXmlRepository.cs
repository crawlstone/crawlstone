using System.Xml.Linq;
using Marten;
using Microsoft.AspNetCore.DataProtection.Repositories;

namespace Crawlstone.Engine.Infrastructure.Security.DataProtection;

/// <summary>
/// Keeps the Data Protection key ring in Postgres, so sessions and secrets outlive a deploy.
/// </summary>
public sealed class MartenXmlRepository(IDocumentStore store) : IXmlRepository
{
    public IReadOnlyCollection<XElement> GetAllElements()
    {
        using var session = store.QuerySession();

        // The interface is synchronous, Marten 9 asynchronous only; ASP.NET has no synchronization context to deadlock
        var keys = session
            .Query<DataProtectionKey>()
            .ToListAsync()
            .GetAwaiter()
            .GetResult();

        return [.. keys.Select(key => XElement.Parse(key.Xml))];
    }

    // Data Protection names each key `key-<id>`, unique for as long as the ring keeps it
    public void StoreElement(XElement element, string friendlyName)
    {
        using var session = store.LightweightSession();
        session.Store(DataProtectionKey.Of(element, friendlyName));

        // Blocks like the read; the ring gains a key at most once per rotation
        session
            .SaveChangesAsync()
            .GetAwaiter()
            .GetResult();
    }
}
