using Crawlstone.Engine.Infrastructure.Urls;

namespace Crawlstone.Engine.Features.Jobs.Crawling;

/// <summary>
/// Where a crawl may go. A start address that led elsewhere counts at both places, so `example.com` covers
/// `www.example.org` once it has moved there.
/// </summary>
internal sealed class CrawlScope(CrawlRequest request, Uri? landedAt, PathPatterns patterns, MatchTime time)
{
    // Where the crawl starts, and where that led to
    private readonly List<SiteRoot> _roots =
        landedAt is null
            ? [RootAt(request.Url)]
            : [RootAt(request.Url), RootAt(landedAt)];

    /// <summary>Where the site is, for the files it keeps at its root.</summary>
    public Uri Site { get; } = landedAt ?? request.Url;

    /// <summary>Whether the address belongs to the site, so that its links are worth following.</summary>
    public bool Covers(Uri url) => _roots.Exists(root => root.Covers(url, request.Subdomains));

    /// <summary>Whether a page at this address is one of the crawl.</summary>
    public bool Takes(Uri url)
    {
        var roots = _roots.FindAll(root => root.Covers(url, request.Subdomains));

        var isInside = roots.Count == 0
            ? request.ExternalLinks
            : request.EntireDomain || roots.Exists(root => root.IsAbove(url));

        return isInside && patterns.Allow(url, time);
    }

    // Written like the pages it is compared with
    private static SiteRoot RootAt(Uri url) => new(PageAddress.Of(url));
}
