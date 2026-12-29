using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Http;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Fetch.Robots;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Map.Sitemaps;

// Reads the sitemaps of a site: those its robots.txt names, or else the ones at the usual places
internal sealed class SitemapReader(
    IPageFetcher fetcher, SiteRobots robots, SitemapCache cache, NetworkClock clock)
{
    // With all the waiting for a slow host, and for the pages other jobs have there
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(10);

    private static readonly string[] UsualPlaces = ["/sitemap.xml", "/sitemap_index.xml"];

    // Reads until the reading is full or its time is over; what can't be read is left out
    public async Task ReadAsync(Uri site, SitemapReading reading, CancellationToken cancellationToken)
    {
        using var deadline = new Deadline(Limit, clock, cancellationToken);

        try
        {
            var file = await robots.ReadAsync(site, reading.Owner.Options, deadline.Token);
            await ReadAsync(reading, UrlsOf(site, file.Sitemaps), areNamed: true, deadline);
            if (reading.IsEmpty) await ReadAsync(reading, UrlsOf(site, UsualPlaces), areNamed: false, deadline);
        }
        catch (OperationCanceledException) when (deadline.HasPassed)
        {
            // What came until then is worth a visit
        }
    }

    private async Task ReadAsync(
        SitemapReading reading, IEnumerable<Uri> files, bool areNamed, Deadline deadline)
    {
        reading.Start(files, areNamed);

        while (reading.TakeFile() is { } file)
        {
            await ReadAsync(reading, file, deadline.Token);
        }
    }

    private async Task ReadAsync(SitemapReading reading, Uri file, CancellationToken cancellationToken)
    {
        if (await cache.FindAsync(file, reading.Caching, cancellationToken) is { } known)
        {
            reading.Add(known, cancellationToken);
            return;
        }

        await using var place = await reading.Enter(file, cancellationToken);
        var start = clock.Now;
        var page = await FetchAsync(file, reading, cancellationToken);
        await AddAsync(reading, file, page, cancellationToken);
        reading.Spend(clock.Since(start));
    }

    private async Task AddAsync(
        SitemapReading reading, Uri file, FetchedPage? page, CancellationToken cancellationToken)
    {
        if (page is not null && IsMissing(page, reading.IsGuess)) return;

        if (page is not { StatusCode: >= 200 and < 300 })
        {
            reading.Miss();
            return;
        }

        var content = SitemapParser.Parse(page.Body, page.FinalUrl);
        reading.Add(content, cancellationToken);

        // Last, so that a time that runs out meanwhile takes no page away
        await cache.StoreAsync(file, page, content, reading.Caching, cancellationToken);
    }

    // Some servers refuse what they don't have
    private static bool IsMissing(FetchedPage page, bool isGuess) =>
        page.StatusCode is StatusCodes.Status404NotFound or StatusCodes.Status410Gone
        || (isGuess && page.StatusCode is >= 400 and < 500 and not StatusCodes.Status429TooManyRequests);

    // Null for a file that doesn't come
    private async Task<FetchedPage?> FetchAsync(Uri file, SitemapReading reading, CancellationToken cancellationToken)
    {
        var (site, options) = reading.Owner;
        var delay = await robots.FindDelayAsync(file, options, cancellationToken);

        // Another site may hold the file, and what the caller sends is not meant for it
        var headers = Origins.KeepsHeaders(site, file)
            ? options.Headers
            : new Dictionary<string, string>();

        // Where the file redirects, the host is asked again
        var needs = FetchNeeds.Plain with
        {
            HostDelay = delay
        };

        var request = new FetchRequest(
            Url: file,
            Needs: needs,
            Headers: headers,
            SkipTls: options.SkipTlsVerification,
            Proxy: options.Proxy,
            Country: options.Country,
            Languages: options.Languages,
            Timeout: reading.TimeLeft,
            Purpose: FetchPurpose.Sitemap)
        {
            Traffic = reading.Traffic
        };

        try
        {
            var outcome = await fetcher.FetchAsync(request, cancellationToken);

            return outcome.Page;
        }
        catch (CrawlstoneException)
        {
            return null;
        }
    }

    private static IEnumerable<Uri> UrlsOf(Uri site, IEnumerable<string> texts) =>
        texts
            .Select(text => Uri.TryCreate(site, text, out var url) ? url : null)
            .OfType<Uri>();
}
