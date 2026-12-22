using System.Collections.Concurrent;
using System.Globalization;
using Flint.Features.Scraping;
using Flint.Infrastructure.Callers;

namespace Flint.Tests.Features.Jobs.Support;

// Answers for the sites a test scripts, every other page is really scraped
public sealed class ScriptedScraper(IScraper real) : IScraper
{
    private readonly ConcurrentDictionary<string, ScriptedSite> _sites = new();

    private int _numbered;

    // A site no other test touches
    public ScriptedSite NewSite()
    {
        var number = Interlocked.Increment(ref _numbered).ToString(CultureInfo.InvariantCulture);

        return _sites.GetOrAdd($"scripted-{number}.example", host => new ScriptedSite(host));
    }

    public Task<ScrapeResult> ScrapeAsync(ScrapeRequest request, Caller caller, CancellationToken cancellationToken) =>
        _sites.TryGetValue(request.Url.Host, out var site)
            ? site.ScrapeAsync(request, caller, cancellationToken)
            : real.ScrapeAsync(request, caller, cancellationToken);
}
