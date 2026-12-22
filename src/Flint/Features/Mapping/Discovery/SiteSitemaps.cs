using Flint.Features.Jobs;
using Flint.Features.Jobs.Crawling;
using Flint.Features.Jobs.Crawling.Sitemaps;

namespace Flint.Features.Mapping.Discovery;

/// <summary>Reads the sitemaps of a site for a map. The gate of the host alone paces it: a caller waits.</summary>
internal sealed class SiteSitemaps(SitemapReader sitemaps)
{
    public async Task<SitemapPages> ReadAsync(MapRun run, Uri site, MapScope scope)
    {
        var request = new CrawlRequest
        {
            Url = run.Request.Url
        };

        var reading = new SitemapReading(request, Admitted, run.MostPages)
        {
            Enter = (_, _) => Task.FromResult<IAsyncDisposable>(new FreeEntry())
        };

        try
        {
            await sitemaps.ReadAsync(site, reading, run.Deadline.Token);
        }
        catch (OperationCanceledException) when (run.Deadline.HasPassed)
        {
            // What came until then counts
        }

        var pages = reading.Pages
            .Select(page => page.Url)
            .ToList();
        var isComplete = reading.WaitingFiles == 0 || pages.Count >= run.MostPages;

        return new SitemapPages(pages, isComplete);

        IEnumerable<FoundPage> Admitted(IEnumerable<Uri> urls) =>
            scope
                .Admit(urls)
                .Select(url => new FoundPage(url, MapAddress.KeyOf(url), 0));
    }

    private sealed class FreeEntry : IAsyncDisposable
    {
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
