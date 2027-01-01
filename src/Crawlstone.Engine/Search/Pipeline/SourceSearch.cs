using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Search.Options;
using Crawlstone.Engine.Search.Providers;
using Crawlstone.Engine.Search.Requests;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Search.Pipeline;

// One source of a search: the providers in their order until one answers, page by page
internal sealed class SourceSearch(
    IEnumerable<ISearchProvider> providers, IOptionsMonitor<SearchOptions> options, ProviderCooldowns cooldowns,
    NetworkClock clock, ILogger<SourceSearch> logger)
{
    private const int MaxPages = 5;

    // A provider that hangs leaves the next one some of the search's time
    private static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(10);

    public bool HasProvider(SearchSource source) => ProvidersOf(source).Count > 0;

    // Never fails for a provider's sake; a caller that gave up is the only exception
    public async Task<SourceOutcome> SearchAsync(SearchRequest request, SearchSource source, SearchLimits limits)
    {
        var deadline = limits.Deadline;
        var failures = new List<string>();
        SearchProviderKind? foundNothing = null;

        foreach (var provider in ProvidersOf(source))
        {
            if (deadline.Token.IsCancellationRequested) break;

            var name = ProviderNames.Of(provider.Kind);
            if (cooldowns.FindRest(provider.Kind) is { } why)
            {
                failures.Add($"{name}: rests for a while, since it {why}.");
                continue;
            }

            if (!limits.PaidCalls.TryTake(provider))
            {
                failures.Add($"{name}: not asked, since this search may make no more paid calls.");
                continue;
            }

            var settings = cooldowns.Settings;

            try
            {
                var outcome = await PageThroughAsync(provider, request, source, limits);

                return outcome with
                {
                    Failures = failures
                };
            }
            catch (SearchProviderException failure) when (failure.FoundNothing)
            {
                SearchTelemetry.ProviderCalled(provider.Kind, "ok");
                foundNothing = provider.Kind;
                failures.Add($"{name}: {failure.Message}.");
            }
            catch (SearchProviderException failure)
            {
                Note(provider, source, failure, settings);
                failures.Add($"{name}: {failure.Message}.");
            }
            catch (OperationCanceledException) when (deadline.HasPassed)
            {
                failures.Add($"{name}: did not answer in time.");
            }
        }

        // Cancelled without the time having passed: the caller left
        if (!deadline.HasPassed) deadline.Token.ThrowIfCancellationRequested();

        return new SourceOutcome(source)
        {
            Provider = foundNothing,
            Failures = foundNothing is null ? failures : [],
            Warnings = foundNothing is null ? [] : failures
        };
    }

    private IReadOnlyList<ISearchProvider> ProvidersOf(SearchSource source) =>
    [
        .. options.CurrentValue
            .FindOrder()
            .SelectMany(kind => providers.Where(provider => provider.Kind == kind))
            .Where(provider => provider.IsConfigured && provider.Sources.Contains(source))
    ];

    private async Task<SourceOutcome> PageThroughAsync(
        ISearchProvider provider, SearchRequest request, SearchSource source, SearchLimits limits)
    {
        var deadline = limits.Deadline;
        var collector = new HitCollector(request, source);
        var warnings = new List<string>();
        var location = request.Location;

        for (var page = 1; page <= MaxPages; page++)
        {
            var query = QueryOf(request, source, page) with
            {
                Location = location
            };

            if (!provider.HasPage(query)) break;

            // The first page's call was taken when the provider was chosen
            if (page > 1 && !limits.PaidCalls.TryTake(provider))
            {
                warnings.Add(
                    $"{ProviderNames.Of(provider.Kind)} was asked for no further page: this search may make no more "
                    + "paid calls.");
                break;
            }

            var settings = cooldowns.Settings;
            ProviderResult result;

            try
            {
                result = await CallAsync(provider, query, deadline);
            }
            catch (SearchProviderException failure) when (page > 1)
            {
                // What the first pages brought is worth more than another provider's first one
                Note(provider, source, failure, settings);
                warnings.Add($"{ProviderNames.Of(provider.Kind)} gave no further page: it {failure.Message}.");
                break;
            }
            catch (OperationCanceledException) when (page > 1 && deadline.HasPassed)
            {
                warnings.Add($"{ProviderNames.Of(provider.Kind)} gave no further page: the search ran out of time.");
                break;
            }

            warnings.AddRange(result.Warnings);

            // The first page tells what counts; a place it was not searched at is not tried again on the others
            if (page == 1)
            {
                if (PlaceWarning.Of(provider.Kind, query, result) is { } warning) warnings.Add(warning);
                if (!result.SearchedAtLocation) location = null;
            }

            var added = collector.Add(result.Hits);
            if (collector.IsFull) break;
            if (added > 0) continue;

            // Without a failure these were simply all
            if (page > 1 && result.HasFailedEngines)
                warnings.Add(
                    $"{ProviderNames.Of(provider.Kind)} gave no further page: it found nothing new, and some "
                    + "engines it asked did not answer.");
            break;
        }

        return new SourceOutcome(source)
        {
            Provider = provider.Kind,
            Hits = collector.Hits,
            Warnings = [.. warnings.Distinct()]
        };
    }

    private async Task<ProviderResult> CallAsync(ISearchProvider provider, ProviderQuery query, Deadline deadline)
    {
        using var timer = new CancellationTokenSource(CallTimeout, clock.Provider);
        using var call = CancellationTokenSource.CreateLinkedTokenSource(timer.Token, deadline.Token);

        try
        {
            var result = await provider.SearchAsync(query, call.Token);
            ThrowIfAllFailed(result, query);
            SearchTelemetry.ProviderCalled(provider.Kind, "ok");

            return result;
        }
        catch (OperationCanceledException exception) when (!deadline.Token.IsCancellationRequested)
        {
            throw new SearchProviderException(SearchFailureReason.Timeout, "did not answer in time", exception);
        }
    }

    // SearXNG answers 200 with nothing when its engines are refused, which is no search without a hit
    private static void ThrowIfAllFailed(ProviderResult result, ProviderQuery query)
    {
        if (query.Page == 1 && result.Hits.Count == 0 && result.HasFailedEngines)
            throw new SearchProviderException(
                SearchFailureReason.Unavailable,
                result.DoMostEnginesAnswer
                    ? "found nothing, and some engines it asked did not answer"
                    : "found nothing, since engines it asked did not answer")
            {
                FoundNothing = result.DoMostEnginesAnswer
            };
    }

    private static ProviderQuery QueryOf(SearchRequest request, SearchSource source, int page) =>
        new(
            Text: Domains.Narrow(request.Query, request.IncludeDomains, request.ExcludeDomains),
            Source: source,
            Count: request.Limit,
            Page: page,
            TimeRange: request.TimeRange,
            Country: request.Country,
            Language: request.Language,
            Location: request.Location,
            SafeSearch: request.SafeSearch);

    // Neither the query nor the exception: an address in its message may hold one
    private void Note(
        ISearchProvider provider, SearchSource source, SearchProviderException failure, int settings)
    {
        cooldowns.Note(provider.Kind, failure, settings);
        SearchTelemetry.ProviderCalled(provider.Kind, failure.Reason.ToString());
        logger.LogWarning(
            "Search provider {Provider} failed for {Source}: {Reason}, it {Detail}",
            provider.Kind, source, failure.Reason, failure.Message);
    }
}
