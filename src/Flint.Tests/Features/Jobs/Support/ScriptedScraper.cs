using Flint.Features.Fetching;
using Flint.Features.Scraping;
using Flint.Infrastructure.Callers;

namespace Flint.Tests.Features.Jobs.Support;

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
