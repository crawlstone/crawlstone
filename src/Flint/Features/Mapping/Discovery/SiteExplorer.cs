using Flint.Infrastructure.Errors;

namespace Flint.Features.Mapping.Discovery;

/// <summary>
/// Looks for the pages of a site in its sitemaps, on its start page and in the page cache, side by side. What one of
/// them can't tell is a warning, and an error only when none knows a page.
/// </summary>
internal sealed class SiteExplorer(SiteSitemaps sitemaps, StartPageReader startPages, CachedAddresses cache)
{
    public async Task<MapFindings> ExploreAsync(MapRun run)
    {
        var (request, scope) = (run.Request, new MapScope(run.Request));
        var readsPage = request.Sitemap is not SitemapMode.Only;

        var reading = ReadSitemapsAsync(run, request.Url, scope);
        var visit = readsPage
            ? startPages.ReadAsync(run)
            : Task.FromResult(StartPage.None);

        await Task.WhenAll(reading, visit);
        var listed = await reading;
        var start = await visit;

        // The address may have moved to a site whose sitemaps nobody has asked for
        if (!readsPage && listed.Pages.Count == 0) start = await startPages.ReadAsync(run);

        var site = start.Result?.FinalUrl;
        var hasMoved = site is not null && !scope.Covers(scope.AddressOf(site));

        if (hasMoved)
        {
            scope.Add(site!);
            var others = await ReadSitemapsAsync(run, site!, scope);
            listed = listed.With(others);
        }

        var links = new LinkCollection();
        AddAll(links, listed.Pages);

        if (readsPage)
        {
            if (start.HasLinks) AddAll(links, StartPageReader.LinksOf(start.Result!, scope));

            IReadOnlyList<Uri> sites = hasMoved ? [request.Url, site!] : [request.Url];
            var known = await FindCachedAsync(run, sites);
            AddAll(links, scope.Admit(known));
        }

        if (links.Links.Count == 0 && FailureOf(run, start) is { } failure) throw new FlintException(failure);

        return new MapFindings(links.Links, WarningsOf(run, start, listed));
    }

    private async Task<SitemapPages> ReadSitemapsAsync(MapRun run, Uri site, MapScope scope) =>
        run.Request.Sitemap is SitemapMode.Skip
            ? SitemapPages.None
            : await sitemaps.ReadAsync(run, site, scope);

    private async Task<IReadOnlyList<Uri>> FindCachedAsync(MapRun run, IReadOnlyList<Uri> sites) =>
        run.Request.UseCache
            ? await cache.FindAsync(run, sites)
            : [];

    private static void AddAll(LinkCollection links, IEnumerable<Uri> urls) =>
        AddAll(links, urls.Select(url => new MapLink(url, null, null, null)));

    private static void AddAll(LinkCollection links, IEnumerable<MapLink> others)
    {
        foreach (var link in others)
        {
            links.Add(link);
        }
    }

    private static FlintError? FailureOf(MapRun run, StartPage start) =>
        run.Deadline.HasPassed
            ? new FlintError(ErrorCode.Timeout, $"No page of the site was found within {SecondsOf(run)} seconds.")
            : start.Failure;

    private static IReadOnlyList<string> WarningsOf(MapRun run, StartPage start, SitemapPages listed)
    {
        var isOnlySitemap = run.Request.Sitemap is SitemapMode.Only;
        var warnings = new List<string>();

        // Whatever else is missing is missing for that reason
        if (run.Deadline.HasPassed)
            return [$"The time of {SecondsOf(run)} seconds was over before everything was read."];

        if (!listed.IsComplete) warnings.Add("The site has more sitemaps than could be read, so pages may be missing.");
        if (isOnlySitemap && listed.Pages.Count == 0) warnings.Add("No sitemap that lists a page was found.");
        if (start.Warning is { } warning) warnings.Add(warning);

        return warnings;
    }

    private static string SecondsOf(MapRun run) => $"{run.Request.TimeoutMs / 1_000.0:0.#}";
}
