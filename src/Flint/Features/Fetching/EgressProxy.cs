using System.Net;

namespace Flint.Features.Fetching;

/// <summary>A proxy as a connection needs it; the scheme is `http`, `https` or `socks5`.</summary>
internal sealed record EgressProxy(Uri Address, string? User, string? Password)
{
    public NetworkCredential? Credentials => User is null ? null : new NetworkCredential(User, Password);

    // Never the credentials, which would end up in a log
    public override string ToString() => $"{Address.Scheme}://{Address.Authority}";
}
