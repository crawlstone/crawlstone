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

        using var ending = CancellationTokenSource.CreateLinkedTokenSource(run.Deadline.Token, run.Share.Used);

        try
        {
            await sitemaps.ReadAsync(site, reading, ending.Token);
        }
        catch (OperationCanceledException) when (run.Deadline.HasPassed || run.Share.IsUsed)
        {
            // What came until then counts
        }

        var pages = reading.Pages
            .Select(page => new FoundLink(page.Key, new MapLink(page.Url, null, null, null)))
            .ToList();
        var isComplete = reading.WaitingFiles == 0 || pages.Count >= run.MostPages;

        return new SitemapPages(pages, isComplete);

        IEnumerable<FoundPage> Admitted(IEnumerable<Uri> urls) =>
            scope
                .Admit(urls)
                .Select(url => new FoundPage(url, MapAddress.KeyOf(url), 0))
                .Where(page => run.Share.TryTake(page.Key, page.Url));
    }

    private sealed class FreeEntry : IAsyncDisposable
    {
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
