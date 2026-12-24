using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Mapping.Sitemaps;

namespace Crawlstone.Engine.Features.Mapping.Discovery;

/// <summary>Reads the sitemaps of a site for a map. The gate of the host alone paces it: a caller waits.</summary>
internal sealed class SiteSitemaps(SitemapReader sitemaps)
{
    public async Task<SitemapPages> ReadAsync(MapRun run, Uri site, MapScope scope)
    {
        var owner = new SitemapOwner(run.Request.Url, new RequestOptions());

        var reading = new SitemapReading(owner, Admitted, run.MostPages)
        {
            Limit = TimeSpan.FromMilliseconds(run.Request.TimeoutMs),
            Caching = run.Request.UseCache ? SitemapCaching.ReadAndWrite : SitemapCaching.Write,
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
            .Select(page => new FoundLink(page.Key, new MapLink(page.Url, null, null, page.LastModified)))
            .ToList();
        var isRead = reading.WaitingFiles == 0 && !reading.HasGaps;
        var isComplete = isRead || pages.Count >= run.MostPages;

        return new SitemapPages(pages, isComplete);

        IEnumerable<SitemapPage> Admitted(IEnumerable<ListedPage> listed) =>
            listed
                .SelectMany(page => scope
                    .Admit([page.Url])
                    .Select(url => new SitemapPage(url, MapAddress.KeyOf(url), page.LastModified)))
                .Where(page => run.Share.TryTake(page.Key, page.Url));
    }

    private sealed class FreeEntry : IAsyncDisposable
    {
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
