using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Map.Requests;
using Crawlstone.Engine.Map.Results;

namespace Crawlstone.Engine.Map.Discovery;

// What one source can't tell is a warning, and an error only when none knows a page
internal sealed class SiteExplorer(SiteSitemaps sitemaps, StartPageReader startPages, CachedAddresses cache)
{
    // What had the rest of the time can end that much before the deadline's own timer, and would be told as a gap
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(10);

    public async Task<MapFindings> ExploreAsync(MapRun run, CancellationToken cancellationToken)
    {
        var (request, scope) = (run.Request, new MapScope(run.Request));
        var readsPage = request.Sitemap is not SitemapMode.Only;

        var reading = ReadSitemapsAsync(run, request.Url, scope);
        var asking = FindCachedAsync(run, request.Url);
        var visit = readsPage
            ? startPages.ReadAsync(run)
            : Task.FromResult(StartPage.None);

        await Task.WhenAll(reading, asking, visit);
        var listed = await reading;
        var known = await asking;
        var start = await visit;

        // The address may have moved to a site whose sitemaps nobody has asked for
        if (!readsPage && listed.Pages.Count == 0) start = await startPages.ReadAsync(run);

        var site = start.Result?.FinalUrl;

        if (site is not null && !scope.Covers(scope.AddressOf(site)))
        {
            scope.Add(site);
            var readingThere = ReadSitemapsAsync(run, site, scope);
            var askingThere = FindCachedAsync(run, site);

            await Task.WhenAll(readingThere, askingThere);
            var listedThere = await readingThere;
            var knownThere = await askingThere;
            listed = listed.With(listedThere);
            known = [.. known, .. knownThere];
        }

        // Before the links are put together, which takes a moment but misses nothing
        var isLate = run.Deadline.HasPassed || run.Deadline.Remaining < Moment;
        var sources = new Sources(listed, start, known, isLate);
        var links = Collect(run, scope, sources, cancellationToken);

        if (links.Count == 0 && FailureOf(run, sources) is { } failure) throw new CrawlstoneException(failure);

        bool? sitemapFound = request.Sitemap is SitemapMode.Skip
            ? null
            : listed.IsFound;

        return new MapFindings(links, WarningsOf(run, sources), sitemapFound);
    }

    private async Task<SitemapPages> ReadSitemapsAsync(MapRun run, Uri site, MapScope scope) =>
        run.Request.Sitemap is SitemapMode.Skip
            ? SitemapPages.None
            : await sitemaps.ReadAsync(run, site, scope);

    private async Task<IReadOnlyList<Uri>> FindCachedAsync(MapRun run, Uri site) =>
        run.Request is { UseCache: true, Sitemap: not SitemapMode.Only }
            ? await cache.FindAsync(run, site)
            : [];

    // The caller's token, not the deadline's: what came in time still counts
    private static IReadOnlyList<MapLink> Collect(
        MapRun run, MapScope scope, Sources sources, CancellationToken cancellationToken)
    {
        var (listed, start, known, _) = sources;
        var isLinked = run.Request.Sitemap is not SitemapMode.Only && start.HasLinks;
        var linked = isLinked
            ? StartPageReader.LinksOf(start.Result!, scope)
            : [];

        // A sitemap has taken its room as it was read
        var others = linked
            .Concat(scope.Admit(known).Select(url => new MapLink(url, null, null, null)))
            .Select(link => new FoundLink(link))
            .Where(found => run.Share.TryTake(found.Key, found.Link.Url));

        var links = new LinkCollection();

        foreach (var link in listed.Pages.Concat(others))
        {
            cancellationToken.ThrowIfCancellationRequested();
            links.Add(link);
        }

        return links.Links;
    }

    private static CrawlstoneError? FailureOf(MapRun run, Sources sources)
    {
        if (sources.IsLate)
            return new CrawlstoneError(
                ErrorCode.Timeout, $"No page of the site was found within {SecondsOf(run)} seconds.");

        return run.Share.IsCrowdedOut
            ? new CrawlstoneError(ErrorCode.RateLimited, "Other large maps take all the room. Try again in a minute.")
            {
                RetryAfter = TimeSpan.FromMinutes(1)
            }
            : sources.Start.Failure;
    }

    private static IReadOnlyList<string> WarningsOf(MapRun run, Sources sources)
    {
        var (listed, start, _, isLate) = sources;
        var isOnlySitemap = run.Request.Sitemap is SitemapMode.Only;
        var warnings = new List<string>();

        // Whatever else is missing is missing for that reason
        if (isLate)
            return [$"The time of {SecondsOf(run)} seconds was over before everything was read."];

        if (run.Share.IsCrowdedOut)
            warnings.Add("Other large maps took all the room, so pages may be missing. Try again later.");
        else if (run.Share.IsUsed)
            warnings.Add("The addresses of the site take too much room, so pages may be missing.");
        else if (!listed.IsComplete)
            warnings.Add("Some sitemaps of the site could not be read, or not to their end, so pages may be missing.");
        if (isOnlySitemap && listed.Pages.Count == 0) warnings.Add("No sitemap that lists a page was found.");
        if (start.Warning is { } warning) warnings.Add(warning);

        return warnings;
    }

    private static string SecondsOf(MapRun run) => $"{run.Request.TimeoutMs / 1_000.0:0.#}";

    private sealed record Sources(SitemapPages Listed, StartPage Start, IReadOnlyList<Uri> Known, bool IsLate);
}
