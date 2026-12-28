using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Content.Results;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Map.Requests;
using Crawlstone.Engine.Map.Results;
using Crawlstone.Engine.Scrape;
using Crawlstone.Engine.Scrape.Cache;
using Crawlstone.Engine.Scrape.Formats;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;

namespace Crawlstone.Engine.Map.Discovery;

// Reads the start page of a map as any scrape would, with its robots.txt, limits and cache
internal sealed class StartPageReader(IScraper scraper)
{
    // A menu is what a map is after
    private static readonly ContentOptions WholePage = new()
    {
        MainOnly = false
    };

    public async Task<StartPage> ReadAsync(MapRun run)
    {
        try
        {
            var result = await scraper.ScrapeAsync(RequestOf(run.Request), run.Caller, run.Deadline.Token);

            return new StartPage(result, null);
        }
        catch (CrawlstoneException exception)
        {
            return new StartPage(null, exception.Error);
        }
        catch (OperationCanceledException) when (run.Deadline.HasPassed)
        {
            return StartPage.None;
        }
    }

    private static ScrapeRequest RequestOf(MapRequest request)
    {
        var limits = new RequestOptions
        {
            TimeoutMs = request.TimeoutMs
        };

        var cache = new CacheOptions
        {
            MaxAgeMs = request.UseCache ? null : 0
        };

        return new ScrapeRequest
        {
            Url = request.Url,
            Cache = cache,
            Content = WholePage,
            Formats = [new LinksFormat()],
            Request = limits
        };
    }

    // The page itself, then its links, with the texts that lead to them
    public static IEnumerable<MapLink> LinksOf(ScrapeResult page, MapScope scope)
    {
        var (title, description) = (page.Metadata.Title, page.Metadata.Description);
        var links = page.Links ?? [];

        return
        [
            .. scope.Admit([page.FinalUrl]).Select(url => new MapLink(url, title, description, null)),
            .. scope.Admit(page.DiscoveredLinks).Select(url => new MapLink(url, null, null, null)),
            .. links.SelectMany(Named)
        ];

        IEnumerable<MapLink> Named(PageLink link) =>
            link.Text is not null && Uri.TryCreate(link.Url, UriKind.Absolute, out var target)
                ? scope.Admit([target]).Select(url => new MapLink(url, link.Text, null, null))
                : [];
    }
}
