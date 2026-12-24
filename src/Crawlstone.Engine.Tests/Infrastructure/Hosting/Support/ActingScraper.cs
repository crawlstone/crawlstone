using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Tests.Features.Jobs.Support;

namespace Crawlstone.Engine.Tests.Infrastructure.Hosting.Support;

// Runs actions without a browser: they have begun, and the page is there at once
public sealed class ActingScraper(IScraper real) : IScraper
{
    public Task<ScrapeResult> ScrapeAsync(
        ScrapeRequest request, Caller caller, ActionProgress progress, IScrapeSteps? steps,
        CancellationToken cancellationToken)
    {
        if (request.Browser.Actions.Count == 0)
            return real.ScrapeAsync(request, caller, progress, steps, cancellationToken);

        progress.Begin("click", 0, 1);

        return Task.FromResult(ScriptedSite.PageOf(request.Url));
    }
}
