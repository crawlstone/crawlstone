using System.Net;

namespace Crawlstone.Engine.Fetch.Outbound;

// A proxy as a connection needs it; the scheme is `http`, `https` or `socks5`
internal sealed record EgressProxy(Uri Address, string? User, string? Password)
{
    // Whom to tell how it did
    public Guid Id { get; init; }

    // The two-letter code its owner gave it, null when unknown
    public string? Country { get; init; }

    // Whether the owner allowed it to stand in a private network
    public bool MayBePrivate { get; init; }

    public NetworkCredential? Credentials => User is null ? null : new NetworkCredential(User, Password);

    // Whether it takes the request to that URL itself instead of opening a tunnel
    public bool Carries(Uri url) => Address.Scheme == Uri.UriSchemeHttp && url.Scheme == Uri.UriSchemeHttp;

    // Never the credentials, which would end up in a log
    public override string ToString() => $"{Address.Scheme}://{Address.Authority}";
}
