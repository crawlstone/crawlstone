using System.Text.RegularExpressions;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Jobs.Requests;
using Crawlstone.Engine.Features.Jobs.Running;
using Crawlstone.Engine.Features.Mapping;
using Crawlstone.Engine.Features.Mapping.Sitemaps;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Hosting;
using Crawlstone.Engine.Infrastructure.Urls;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Features.Jobs.Crawling;

/// <summary>Finds out where a crawl goes on from a page. It changes nothing: the finisher adds what it found.</summary>
internal sealed class CrawlExplorer(
    JobRequests requests, SitemapReader sitemaps, CrawlPatterns patterns, Visits visits,
    IOptionsMonitor<JobsOptions> options, NetworkClock clock, ShutdownSignal shutdown)
{
    private const string SlowPatterns = "The path patterns take too long to match.";

    /// <summary>The outcome with its findings; a page that is none of the crawl after all is left out.</summary>
    public async Task<PageOutcome> ExploreAsync(
        PageWork work, PageOutcome outcome, CancellationToken cancellationToken)
    {
        var request = requests.Open<CrawlRequest>(work.Job);
        var limit = Math.Min(request.Limit, options.CurrentValue.MaxPagesPerCrawl);

        var findings = new CrawlFindings
        {
            Limit = limit,
            IsDepthLimited = request.MaxDepth is not null
        };

        if (outcome.Error is { Code: ErrorCode.RobotsDenied } denial)
            return outcome with
            {
                Error = null,
                Omission = new PageOmission("robots_denied", denial.Message),
                Findings = findings with
                {
                    Failure = work.IsStart ? denial.Message : null
                }
            };

        try
        {
            return await ExploreAsync(work, request, outcome, findings, cancellationToken);
        }
        catch (RegexMatchTimeoutException)
        {
            return outcome with
            {
                Findings = findings with
                {
                    Failure = SlowPatterns
                }
            };
        }
    }

    private async Task<PageOutcome> ExploreAsync(
        PageWork work, CrawlRequest request, PageOutcome outcome, CrawlFindings findings,
        CancellationToken cancellationToken)
    {
        var finalUrl = outcome.Result?.FinalUrl;
        var landedAt = work.IsStart
            ? finalUrl
            : work.Progress.LandedAt;
        var scope = new CrawlScope(request, landedAt, patterns.Of(work.Job.Id, request), new MatchTime(clock));
        var finalKey = finalUrl is null
            ? null
            : CrawlAddress.KeyOf(finalUrl, request);
        var isElsewhere = finalKey is not null && finalKey != work.Page.UrlKey;

        // The start is the page the caller named, wherever it leads
        if (isElsewhere && !work.IsStart && !scope.Takes(PageAddress.Of(finalUrl!)))
            return outcome with
            {
                Result = null,
                Omission = new PageOmission("out_of_scope", $"It led to {finalUrl}, which is not part of this crawl."),
                Findings = findings
            };

        var pages = new List<FoundPage>();

        // The count only grows, so nothing is lost by not looking
        if (work.Progress.Discovered < findings.Limit)
        {
            pages.AddRange(LinksOf(work, request, outcome.Result, scope));
            pages.AddRange(await ReadSitemapsAsync(work, request, scope, findings.Limit, cancellationToken));
        }

        return outcome with
        {
            Findings = findings with
            {
                Pages = OnceEach(pages),
                LandedAt = work.IsStart ? finalUrl : null,
                FinalKey = isElsewhere ? finalKey : null
            }
        };
    }

    // An error page may link anywhere, and what is outside the site is a visit of one hop
    private static IEnumerable<FoundPage> LinksOf(
        PageWork work, CrawlRequest request, ScrapeResult? result, CrawlScope scope)
    {
        var isFollowed = request.Sitemap is not SitemapMode.Only
            && result is { StatusCode: < 400 }
            && (request.MaxDepth is not { } most || work.Page.Depth < most)
            && scope.Covers(work.Page.Url)
            && scope.Covers(result.FinalUrl);

        return isFollowed
            ? Admitted(result!.DiscoveredLinks, request, scope, work.Page.Depth + 1)
            : [];
    }

    // Only while the start stands alone: its second try has them from the first one, unless that found none
    private async Task<IEnumerable<FoundPage>> ReadSitemapsAsync(
        PageWork work, CrawlRequest request, CrawlScope scope, int limit, CancellationToken cancellationToken)
    {
        if (!work.IsStart || work.Progress.Discovered > 1 || request.Sitemap is SitemapMode.Skip) return [];

        var isAlone = work.IsSuspect;
        var owner = new SitemapOwner(request.Url, request.Scrape.Request);
        var reading = new SitemapReading(owner, Listed, limit)
        {
            Enter = EnterAsync
        };

        using var ending = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, shutdown.GraceOver);

        try
        {
            await sitemaps.ReadAsync(scope.Site, reading, ending.Token);
        }
        catch (OperationCanceledException) when (HasActed(request) && !cancellationToken.IsCancellationRequested)
        {
            // The host stops, and a start whose actions have run gets no second try: what was found has to do
        }

        return reading.Pages.Select(page => new FoundPage(page.Url, page.Key, Depth: 0));

        IEnumerable<SitemapPage> Listed(IEnumerable<ListedPage> pages) =>
            Admitted(pages.Select(page => page.Url), request, scope, depth: 0)
                .Select(page => new SitemapPage(page.Url, page.Key, LastModified: null));

        async Task<IAsyncDisposable> EnterAsync(Uri file, CancellationToken ct)
        {
            var visit = await visits.EnterAsync(work, file, request.Scrape.Request, isAlone, ct);

            // Two hundred of them would hold up all other jobs
            isAlone = false;
            return visit;
        }
    }

    private static bool HasActed(CrawlRequest request) => request.Scrape.Browser.Actions.Count > 0;

    private static IEnumerable<FoundPage> Admitted(
        IEnumerable<Uri> urls, CrawlRequest request, CrawlScope scope, int depth) =>
        urls
            .Where(LinkRules.IsPage)
            .Select(PageAddress.Of)
            .Where(scope.Takes)
            .Select(url => new FoundPage(url, PageKey.Of(url, request.IgnoreQueryParameters), depth));

    // A page that is in the sitemap too has no depth
    private static List<FoundPage> OnceEach(List<FoundPage> pages) =>
    [
        .. pages
            .GroupBy(page => page.Key, StringComparer.Ordinal)
            .Select(same => same.First() with
            {
                Depth = same.Min(page => page.Depth)
            })
    ];
}
