using Crawlstone.Engine.Infrastructure.Urls;
using Crawlstone.Engine.Jobs.Requests;

namespace Crawlstone.Engine.Jobs.Crawls;

// A start that led elsewhere counts at both places, so example.com covers www.example.org once it moved there
internal sealed class CrawlScope(CrawlRequest request, Uri? landedAt, PathPatterns patterns, MatchTime time)
{
    // Where the crawl starts, and where that led to
    private readonly List<SiteRoot> _roots =
        landedAt is null
            ? [RootAt(request.Url)]
            : [RootAt(request.Url), RootAt(landedAt)];

    // Where the site is, for the files it keeps at its root
    public Uri Site { get; } = landedAt ?? request.Url;

    // Whether the address belongs to the site, so that its links are worth following
    public bool Covers(Uri url) => _roots.Exists(root => root.Covers(url, request.Subdomains));

    // Whether a page at this address is one of the crawl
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
