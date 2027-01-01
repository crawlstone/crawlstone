using Crawlstone.Engine.Activity;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Extraction;
using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Scrape;
using Crawlstone.Engine.Search.Options;
using Crawlstone.Engine.Search.Requests;
using Crawlstone.Engine.Search.Results;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Search.Pipeline;

// From a query to its hits, scraped when asked, all within the request's timeout
internal sealed class Searcher(
    RequestLog log, SourceSearch sources, HitScraper hits, IPageExtractors extractors, NetworkClock clock,
    IOptionsMonitor<SearchOptions> options) : ISearcher
{
    public Task<SearchResult> SearchAsync(SearchRequest request, Caller caller, CancellationToken cancellationToken) =>
        log.RecordAsync(
            RequestKind.Search, caller, entry => SearchAsync(request, caller, entry, cancellationToken));

    private async Task<SearchResult> SearchAsync(
        SearchRequest request, Caller caller, RequestEntry entry, CancellationToken cancellationToken)
    {
        entry.DescribeSearch(request.Query, LoggedSearch.Of(request));
        var checkedRequest = SearchRequestRules.Check(request);

        if (checkedRequest.Scrape is { } scrape)
        {
            var models = new ModelFormats(await extractors.GetAsync(caller, cancellationToken));
            models.EnsureServable(scrape.Formats);
        }

        using var span = SearchTelemetry.Start(checkedRequest);

        try
        {
            var result = await PerformAsync(checkedRequest, caller, cancellationToken);
            SearchTelemetry.Succeeded(span, result.Provider);
            entry.Succeed(result.Warnings);

            return result;
        }
        catch (Exception exception)
        {
            SearchTelemetry.Failed(span, exception);
            throw;
        }
    }

    private async Task<SearchResult> PerformAsync(
        SearchRequest request, Caller caller, CancellationToken cancellationToken)
    {
        EnsureProviders(request);
        using var deadline = new Deadline(
            TimeSpan.FromMilliseconds(request.TimeoutMs), clock, cancellationToken);

        var limits = new SearchLimits(deadline, new(options.CurrentValue.MaxPaidCalls));
        var searches = request.Sources
            .Select(source => sources.SearchAsync(request, source, limits))
            .ToList();

        var outcomes = await Task.WhenAll(searches);
        var result = ResultOf(request, outcomes, deadline);

        return request.Scrape is { } scrape
            ? await hits.ScrapeAsync(result, scrape, caller, deadline)
            : result;
    }

    private void EnsureProviders(SearchRequest request)
    {
        if (request.Sources.Any(sources.HasProvider)) return;

        var error = new CrawlstoneError(
            ErrorCode.SearchUnavailable,
            "No search provider is set up. Add a SearXNG address, or a key for Brave, Serper or "
            + "Litescrape, to the configuration.")
        {
            NotConfigured = true
        };

        throw new CrawlstoneException(error);
    }

    private static SearchResult ResultOf(
        SearchRequest request, IReadOnlyList<SourceOutcome> outcomes, Deadline deadline)
    {
        var answered = outcomes.FirstOrDefault(outcome => outcome.Provider is not null)
            ?? throw new CrawlstoneException(FailureOf(request, outcomes, deadline));

        return new SearchResult
        {
            Web = [.. HitsOf(outcomes, SearchSource.Web).Select((hit, index) => new WebHit(
                index + 1, hit.Url!, hit.Title!, hit.Description))],
            News = [.. HitsOf(outcomes, SearchSource.News).Select((hit, index) => new NewsHit(
                index + 1, hit.Url!, hit.Title!, hit.Description, hit.Date, hit.ImageUrl))],
            Images = [.. HitsOf(outcomes, SearchSource.Images).Select((hit, index) => new ImageHit(
                index + 1, hit.Title!, hit.ImageUrl!, hit.ImageWidth, hit.ImageHeight, hit.Url!))],
            Provider = answered.Provider!.Value,
            Warnings = [.. outcomes.SelectMany(WarningsOf).Distinct()]
        };
    }

    private static IEnumerable<Providers.ProviderHit> HitsOf(
        IReadOnlyList<SourceOutcome> outcomes, SearchSource source) =>
        outcomes.Where(outcome => outcome.Source == source).SelectMany(outcome => outcome.Hits);

    private static IEnumerable<string> WarningsOf(SourceOutcome outcome)
    {
        var source = outcome.Source.ToString().ToLowerInvariant();
        if (outcome.Provider is not { } provider)
            return [$"No {source} results. {string.Join(' ', outcome.Failures)}"];

        var fallbacks = outcome.Failures.Select(failure =>
            $"{failure} {ProviderNames.Of(provider)} answered for {source} instead.");

        return [.. fallbacks, .. outcome.Warnings];
    }

    private static CrawlstoneError FailureOf(
        SearchRequest request, IReadOnlyList<SourceOutcome> outcomes, Deadline deadline)
    {
        if (deadline.HasPassed)
            return new CrawlstoneError(
                ErrorCode.Timeout, $"The search got no answer within {request.TimeoutMs / 1_000.0:0.#} seconds.");

        var reasons = outcomes
            .SelectMany(outcome => outcome.Failures)
            .Distinct();

        return new CrawlstoneError(
            ErrorCode.SearchUnavailable,
            $"Search is unavailable. {string.Join(' ', reasons)}");
    }
}
