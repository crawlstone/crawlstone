using System.Net;

namespace Flint.Features.Fetching.Http;

/// <summary>
/// A proxy of the pool as a handler sees it: an `http` one carries plain requests, for all others Flint opens the
/// tunnel itself, whose failures it can tell apart. A handler gives the password for every 407 it sees, so it gets it
/// only to log in.
/// </summary>
internal sealed class PoolWebProxy(EgressProxy proxy, bool logsIn) : IWebProxy
{
    private readonly CredentialCache? _credentials = logsIn ? CredentialsOf(proxy) : null;

    public ICredentials? Credentials
    {
        get => _credentials;
        set => throw new NotSupportedException("A proxy of the pool keeps its credentials");
    }

    public Uri GetProxy(Uri destination) => proxy.Address;

    public bool IsBypassed(Uri host) => !proxy.Carries(host);

    // Not NTLM or Negotiate: they answer on the same connection, whose other end may be the site by then
    private static CredentialCache? CredentialsOf(EgressProxy proxy)
    {
        if (proxy.Credentials is not { } credentials) return null;

        var cache = new CredentialCache();
        cache.Add(proxy.Address, "Basic", credentials);
        cache.Add(proxy.Address, "Digest", credentials);

        return cache;
    }
}
