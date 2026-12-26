using System.Net;
using Crawlstone.Engine.Fetch.Outbound;

namespace Crawlstone.Engine.Fetch.Http;

// Holds back the password, or the handler would answer a site's 407 with it; https tunnels we open ourselves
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
