using System.Net;

namespace Crawlstone.Engine.Features.Fetching.Http;

/// <summary>
/// A proxy of the pool as a handler sees it: an `http` one carries plain requests, for all others Crawlstone opens the
/// tunnel itself, whose failures it can tell apart. A handler would give the password for every 407, also one of the
/// site, so it never gets it.
/// </summary>
internal sealed class PoolWebProxy(EgressProxy proxy) : IWebProxy
{
    public ICredentials? Credentials
    {
        get => null;
        set => throw new NotSupportedException("A proxy of the pool gets its password from Crawlstone itself");
    }

    public Uri GetProxy(Uri destination) => proxy.Address;

    public bool IsBypassed(Uri host) => !proxy.Carries(host);
}
