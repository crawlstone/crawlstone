using System.Net;

namespace Flint.Features.Fetching.Http;

/// <summary>
/// A proxy of the pool as a handler sees it: an `http` one carries plain requests, for all others Flint opens the
/// tunnel itself, whose failures it can tell apart.
/// </summary>
internal sealed class PoolWebProxy(EgressProxy proxy) : IWebProxy
{
    public ICredentials? Credentials
    {
        get => proxy.Credentials;
        set => throw new NotSupportedException("A proxy of the pool keeps its credentials");
    }

    public Uri GetProxy(Uri destination) => proxy.Address;

    public bool IsBypassed(Uri host) => !proxy.Carries(host);
}
