using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Tests.Features.Jobs.Support;

// Answers for the sites a test scripts, every other page is really scraped
public sealed class ScriptedScraper(IScraper real, ScriptedSites sites) : IScraper
{
    public Task<ScrapeResult> ScrapeAsync(
        ScrapeRequest request, Caller caller, ActionProgress progress, IScrapeSteps? steps,
        CancellationToken cancellationToken) =>
        sites.Find(request.Url.Host) is { } site
            ? site.ScrapeAsync(request, caller, progress, cancellationToken)
            : real.ScrapeAsync(request, caller, progress, steps, cancellationToken);
}
