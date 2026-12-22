using Flint.Features.Fetching;
using Flint.Features.Fetching.Http;
using Flint.Features.Jobs.Running;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Jobs.Crawling.Sitemaps;

/// <summary>Reads the sitemaps of a site: those its robots.txt names, or else the ones at the usual places.</summary>
internal sealed class SitemapReader(IPageFetcher fetcher, SiteRobots robots, NetworkClock clock)
{
    private const int MostFiles = 200;

    // An index in an index in an index
    private const int DeepestIndex = 3;

    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(60);

    private static readonly string[] UsualPlaces = ["/sitemap.xml", "/sitemap_index.xml"];

    /// <summary>
    /// Reads until the reading is full. What can't be read is left out, as is what takes more than a minute.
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
        var waiting = new Queue<(Uri File, int Depth)>(files.Select(file => (file, 0)));

        while (!reading.IsFull && waiting.TryDequeue(out var next))
        {
            if (!reading.Begin(next.File, MostFiles)) continue;

            var content = await FetchAsync(next.File, reading.Request, deadline);
            reading.Add(content.Pages);
            if (next.Depth == DeepestIndex) continue;

            foreach (var file in content.Files)
            {
                waiting.Enqueue((file, next.Depth + 1));
            }
        }
    }

    private async Task<SitemapFile> FetchAsync(Uri file, CrawlRequest crawl, Deadline deadline)
    {
        var options = crawl.Scrape.Request;

        // Another site may hold the file, and what the caller sends is not meant for it
        var headers = Origins.KeepsHeaders(crawl.Url, file)
            ? options.Headers
            : new Dictionary<string, string>();

        var request = new FetchRequest(
            Url: file,
            Needs: FetchNeeds.Plain,
            Headers: headers,
            SkipTls: options.SkipTlsVerification,
            Proxy: options.Proxy,
            Country: options.Country,
            Languages: options.Languages,
            Timeout: Limit,
            Purpose: FetchPurpose.Sitemap);

        try
        {
            var outcome = await fetcher.FetchAsync(request, deadline.Token);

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
