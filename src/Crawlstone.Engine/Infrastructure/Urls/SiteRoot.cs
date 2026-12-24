using Crawlstone.Engine.Infrastructure.Urls.Suffixes;

namespace Crawlstone.Engine.Infrastructure.Urls;

/// <summary>An address a crawl or a map starts from, and what of its site lies below.</summary>
internal sealed class SiteRoot(Uri url)
{
    private readonly string _host = HostOf(url);

    private readonly string? _domain = PublicSuffixes.RegistrableDomainOf(url);

    // `/docs/intro` covers `/docs/`
    private readonly string _folder = url.AbsolutePath[..(url.AbsolutePath.LastIndexOf('/') + 1)];

    public bool Covers(Uri other, bool withSubdomains) =>
        IsSameHost(other) || (withSubdomains && IsSameDomain(other));

    // Another host of the domain has folders of its own
    public bool IsAbove(Uri other) =>
        !IsSameHost(other) || other.AbsolutePath.StartsWith(_folder, StringComparison.Ordinal);

    private bool IsSameHost(Uri other) => HostOf(other) == _host;

    private bool IsSameDomain(Uri other) =>
        _domain is not null && PublicSuffixes.RegistrableDomainOf(other) == _domain;

    // `www.` doesn't tell two hosts apart, nor do http and https, as in the key of a page
    private static string HostOf(Uri url)
    {
        var host = url.IdnHost.TrimEnd('.').ToLowerInvariant();
        var name = host.StartsWith("www.", StringComparison.Ordinal)
            ? host[4..]
            : host;

        return url.IsDefaultPort
            ? name
            : $"{name}:{url.Port}";
    }
}
