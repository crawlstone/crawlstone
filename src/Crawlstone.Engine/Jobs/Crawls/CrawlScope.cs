using Crawlstone.Engine.Infrastructure.Urls;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.ValueObjects;

namespace Crawlstone.Engine.Jobs.Crawls;

// A start that led elsewhere counts at both places, so example.com covers www.example.org once it moved there
internal sealed class CrawlScope(
    CrawlRequest request, JobFacade facade, Uri? landedAt, PathPatterns patterns, MatchTime time)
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

        if (roots.Count == 0 && IsHomepageToLeaveOut(url)) return false;

        var isInside = roots.Count == 0
            ? request.ExternalLinks
            : request.EntireDomain || roots.Exists(root => root.IsAbove(url));

        return isInside && patterns.Allow(url, time);
    }

    // Whether only being the homepage of another site keeps the page out
    public bool LeavesOutHomepage(Uri url) =>
        request.ExternalLinks && !Covers(url) && IsHomepageToLeaveOut(url) && patterns.Allow(url, time);

    // Firecrawl's crawls leave them out; a native one takes every link
    private bool IsHomepageToLeaveOut(Uri url) => facade is JobFacade.Compat && url.AbsolutePath is "/";

    // Written like the pages it is compared with
    private static SiteRoot RootAt(Uri url) => new(PageAddress.Of(url));
}
