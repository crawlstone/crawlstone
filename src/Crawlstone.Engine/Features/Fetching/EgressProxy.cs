using System.Net;

namespace Crawlstone.Engine.Features.Fetching;

/// <summary>A proxy as a connection needs it; the scheme is `http`, `https` or `socks5`.</summary>
internal sealed record EgressProxy(Uri Address, string? User, string? Password)
{
    /// <summary>Whom to tell how it did.</summary>
    public Guid Id { get; init; }

    /// <summary>Whether the owner allowed it to stand in a private network.</summary>
    public bool MayBePrivate { get; init; }

    public NetworkCredential? Credentials => User is null ? null : new NetworkCredential(User, Password);

    /// <summary>Whether it takes the request to that URL itself instead of opening a tunnel.</summary>
    public bool Carries(Uri url) => Address.Scheme == Uri.UriSchemeHttp && url.Scheme == Uri.UriSchemeHttp;

    // Never the credentials, which would end up in a log
    public override string ToString() => $"{Address.Scheme}://{Address.Authority}";
}
