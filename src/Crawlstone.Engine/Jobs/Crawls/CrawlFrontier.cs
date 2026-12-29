using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Runs;
using Marten;

namespace Crawlstone.Engine.Jobs.Crawls;

// The pages a crawl knows, within a change of it: under the lock nobody else adds one
internal sealed class CrawlFrontier(IDocumentSession session, JobChange change)
{
    private const int PagesAtOnce = 1_000;

    // A page may link to any number of them
    private const int MostUnasked = 1_000;

    // Whether another page stands for the address this one led to, or is about to
    public async Task<bool> HasAnotherAsync(
        JobPage page, CrawlFindings? findings, CancellationToken cancellationToken)
    {
        if (findings?.FinalKey is not { } key) return false;

        return await session
            .Query<JobPage>()
            .Where(other =>
                other.JobId == change.JobId
                && (other.UrlKey == key || other.FinalKey == key)
                && other.Id != page.Id
                && other.State != JobPageState.Failed
                && other.State != JobPageState.Skipped)
            .AnyAsync(cancellationToken);
    }

    // Adds what the page found and the crawl doesn't know yet, up to the limit of its pages
    public async Task AddAsync(JobPage page, CrawlFindings findings, CancellationToken cancellationToken)
    {
        if (findings.LandedAt is { } landedAt) change.Land(landedAt);

        await AddHomepagesAsync(page, findings, cancellationToken);
        await AddPagesAsync(page, findings, cancellationToken);
    }

    private async Task AddHomepagesAsync(JobPage page, CrawlFindings findings, CancellationToken cancellationToken)
    {
        foreach (var found in findings.ExternalHomepages.Chunk(PagesAtOnce))
        {
            var room = MostUnasked - change.Progress.Unasked;
            if (room <= 0) return;

            var known = await FindKnownAsync(found, cancellationToken);

            foreach (var homepage in found.Where(candidate => !known.Contains(candidate.Key)).Take(room))
            {
                change.AddUnasked(NewPage(homepage, page), PageOmission.ExternalHomepage);
            }
        }
    }

    private async Task AddPagesAsync(JobPage page, CrawlFindings findings, CancellationToken cancellationToken)
    {
        foreach (var found in findings.Pages.Chunk(PagesAtOnce))
        {
            var room = findings.Limit - change.Progress.Taken;
            if (room <= 0) return;

            var known = await FindKnownAsync(found, cancellationToken);
            if (findings.FinalKey is { } own) known.Add(own);
            if (findings.IsDepthLimited) await BringNearerAsync(found, cancellationToken);

            foreach (var next in found.Where(candidate => !known.Contains(candidate.Key)).Take(room))
            {
                change.Add(NewPage(next, page));
            }
        }
    }

    private async Task<HashSet<string>> FindKnownAsync(FoundPage[] found, CancellationToken cancellationToken)
    {
        var keys = KeysOf(found);

        var pages = await session
            .Query<JobPage>()
            .Where(page => page.JobId == change.JobId && page.UrlKey.IsOneOf(keys))
            .Select(page => page.UrlKey)
            .ToListAsync(cancellationToken);

        var ends = await session
            .Query<JobPage>()
            .Where(page => page.JobId == change.JobId && page.FinalKey!.IsOneOf(keys))
            .Select(page => page.FinalKey!)
            .ToListAsync(cancellationToken);

        return new HashSet<string>(pages.Concat(ends), StringComparer.Ordinal);
    }

    // A page first seen on a detour would count as too deep, and what is behind it would stay out
    private async Task BringNearerAsync(FoundPage[] found, CancellationToken cancellationToken)
    {
        var keys = KeysOf(found);
        var nearest = found.Min(page => page.Depth);

        var waiting = await session
            .Query<JobPage>()
            .Where(page =>
                page.JobId == change.JobId
                && page.State == JobPageState.Pending
                && page.Depth > nearest
                && page.UrlKey.IsOneOf(keys))
            .ToListAsync(cancellationToken);

        var depthOf = found.ToDictionary(page => page.Key, page => page.Depth);

        foreach (var page in waiting.Where(page => page.Depth > depthOf[page.UrlKey]))
        {
            var nearer = page with
            {
                Depth = depthOf[page.UrlKey]
            };

            change.Replace(nearer);
        }
    }

    private JobPage NewPage(FoundPage found, JobPage parent) =>
        new()
        {
            Id = Guid.CreateVersion7(change.Now),
            JobId = parent.JobId,
            Ordinal = change.Progress.Discovered + 1,
            Url = found.Url,
            UrlKey = found.Key,
            Depth = found.Depth
        };

    private static string[] KeysOf(FoundPage[] found) => [.. found.Select(page => page.Key)];
}
