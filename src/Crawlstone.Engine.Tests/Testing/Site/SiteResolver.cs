using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using Crawlstone.Engine.Features.Fetching.Addresses;

namespace Crawlstone.Engine.Tests.Testing.Site;

// Knows the site's hosts and what a test scripts, and nothing else: no test looks up a real name
public sealed class SiteResolver : IHostResolver
{
    private readonly ConcurrentDictionary<string, Queue<IPAddress[]>> _scripted = new();

    private readonly ConcurrentQueue<string> _lookups = new();

    public IReadOnlyList<string> Lookups => [.. _lookups];

    // One set of addresses per lookup, the last one from then on
    public SiteResolver Answer(string host, params IPAddress[][] answers)
    {
        _scripted[host] = new Queue<IPAddress[]>(answers);
        return this;
    }

    Task<IReadOnlyList<IPAddress>> IHostResolver.ResolveAsync(string host, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _lookups.Enqueue(host);

        return Task.FromResult(AddressesOf(host));
    }

    private IReadOnlyList<IPAddress> AddressesOf(string host)
    {
        if (_scripted.TryGetValue(host, out var answers))
        {
            lock (answers) return answers.Count > 1 ? answers.Dequeue() : answers.Peek();
        }

        return SiteHosts.All.Contains(host)
            ? [IPAddress.Loopback]
            : throw new SocketException((int)SocketError.HostNotFound);
    }
}
