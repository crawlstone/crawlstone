using Flint.Features.Fetching;
using Flint.Features.Fetching.Http;
using Flint.Features.Fetching.Robots;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Jobs.Crawling.Sitemaps;

/// <summary>Reads the sitemaps of a site: those its robots.txt names, or else the ones at the usual places.</summary>
internal sealed class SitemapReader(IPageFetcher fetcher, SiteRobots robots, NetworkClock clock)
{
    // With all the waiting for a slow host, and for the pages other jobs have there
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(10);

    private static readonly string[] UsualPlaces = ["/sitemap.xml", "/sitemap_index.xml"];

    /// <summary>
    /// Reads until the reading is full or its time is over. What can't be read is left out.
    /// </summary>
    public async Task ReadAsync(Uri site, SitemapReading reading, CancellationToken cancellationToken)
    {
        using var deadline = new Deadline(Limit, clock, cancellationToken);

        try
        {
            var file = await robots.ReadAsync(site, reading.Request.Scrape.Request, deadline.Token);
            await ReadAsync(reading, UrlsOf(site, file.Sitemaps), deadline);
            if (reading.IsEmpty) await ReadAsync(reading, UrlsOf(site, UsualPlaces), deadline);
        }
        catch (OperationCanceledException) when (deadline.HasPassed)
        {
            // What came until then is worth a visit
        }
    }

    private async Task ReadAsync(SitemapReading reading, IEnumerable<Uri> files, Deadline deadline)
    {
        reading.Start(files);

        while (reading.TakeFile() is { } file)
        {
            await ReadAsync(reading, file, deadline.Token);
        }
    }

    private async Task ReadAsync(SitemapReading reading, Uri file, CancellationToken cancellationToken)
    {
        await using var place = await reading.Enter(file, cancellationToken);
        var start = clock.Now;
        var content = await FetchAsync(file, reading, cancellationToken);

        reading.Add(content, cancellationToken);
        reading.Spend(clock.Since(start));
    }

    private async Task<SitemapFile> FetchAsync(Uri file, SitemapReading reading, CancellationToken cancellationToken)
    {
        var crawl = reading.Request;
        var options = crawl.Scrape.Request;
        var delay = await robots.FindDelayAsync(file, options, cancellationToken);

        // Another site may hold the file, and what the caller sends is not meant for it
        var headers = Origins.KeepsHeaders(crawl.Url, file)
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
            Purpose: FetchPurpose.Sitemap);

        try
        {
            var outcome = await fetcher.FetchAsync(request, cancellationToken);

            return outcome.Page.StatusCode is >= 200 and < 300
                ? SitemapParser.Parse(outcome.Page.Body, outcome.Page.FinalUrl)
                : SitemapFile.Empty;
        }
        catch (FlintException)
        {
            return SitemapFile.Empty;
        }
    }

    private static IEnumerable<Uri> UrlsOf(Uri site, IEnumerable<string> texts) =>
        texts
            .Select(text => Uri.TryCreate(site, text, out var url) ? url : null)
            .OfType<Uri>();
}
