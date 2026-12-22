using Flint.Features.Fetching;
using Flint.Features.Jobs.Crawling.Suffixes;
using Flint.Features.Scraping.Caching;
using Marten;
using Marten.Linq.MatchesSql;

namespace Flint.Features.Mapping.Discovery;

/// <summary>The addresses of a site among the pages somebody scraped lately. A map never fails for them.</summary>
internal sealed class CachedAddresses(
    IDocumentStore store, TimeProvider time, NetworkClock clock, ILogger<CachedAddresses> logger)
{
    // Backwards, so that all hosts of a domain begin the same
    public const string Host = "reverse(split_part(split_part(data ->> 'FinalUrl', '/', 3), ':', 1))";

    private const int Most = 10_000;

    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(2);

    public async Task<IReadOnlyList<Uri>> FindAsync(MapRun run, IReadOnlyList<Uri> sites)
    {
        using var limit = new Deadline(Limit, clock, run.Deadline.Token);

        try
        {
            var pages = new List<Uri>();

            foreach (var site in sites)
            {
                var found = await FindAsync(site, run.Request.IncludeSubdomains, limit.Token);
                pages.AddRange(found);
            }

            return pages;
        }
        catch (Exception exception) when (run.Deadline.HasPassed || !run.Deadline.Token.IsCancellationRequested)
        {
            if (!run.Deadline.HasPassed) logger.LogWarning(exception, "The cached pages of a site can't be read");
            return [];
        }
    }

    private async Task<IReadOnlyList<Uri>> FindAsync(
        Uri site, bool withSubdomains, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var (host, others) = PatternsOf(site, withSubdomains);
        await using var session = store.QuerySession();

        // What a query holds may be meant for the caller who scraped the page alone
        return await session
            .Query<CachedPage>()
            .Where(page => page.MatchesSql($"({Host} = ? or {Host} like ?)", host, others))
            .Where(page => page.MatchesSql("strpos(data ->> 'FinalUrl', chr(63)) = 0"))
            .Where(page => page.ExpiresAt > now)
            .OrderByDescending(page => page.FetchedAt)
            .Select(page => page.FinalUrl)
            .Take(Most)
            .ToListAsync(cancellationToken);
    }

    // The host, and those that count with it: all of its domain, or the one with `www.`
    private static (string Host, string Others) PatternsOf(Uri site, bool withSubdomains)
    {
        var name = site.IdnHost.TrimEnd('.').ToLowerInvariant();
        var domain = withSubdomains
            ? PublicSuffixes.RegistrableDomainOf(site)
            : null;
        if (domain is not null) return (Reversed(domain), Reversed($".{domain}") + "%");

        var bare = name.StartsWith("www.", StringComparison.Ordinal)
            ? name[4..]
            : name;

        return (Reversed(bare), Reversed($"www.{bare}"));
    }

    private static string Reversed(string text)
    {
        var characters = text.ToCharArray();
        Array.Reverse(characters);

        return new string(characters);
    }
}
