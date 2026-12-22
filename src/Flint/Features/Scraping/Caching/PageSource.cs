using Flint.Features.Fetching;
using Flint.Features.Fetching.Ladder;
using Flint.Features.Scraping.Requests;
using Flint.Infrastructure.Errors;
using Microsoft.Extensions.Options;

namespace Flint.Features.Scraping.Caching;

/// <summary>Gets the page of a request: from the cache, from a fetch already under way, or from the site.</summary>
internal sealed class PageSource(
    IPageFetcher fetcher, PageCache cache, PageFlights flights, IOptionsMonitor<PageCacheOptions> options,
    NetworkClock clock)
{
    // A slow database may delay the answer this much, so that the next request finds the page in the cache
    private static readonly TimeSpan LongestStoreWait = TimeSpan.FromSeconds(2);

    // And no more than this of the time left, since the page still has to be read
    private const double ShareOfStoreWait = 0.1;

    // The fetch has the same time as the request, and tells at its end which rungs it tried
    private static readonly TimeSpan LongestLastWord = TimeSpan.FromSeconds(1);

    private static readonly TimeSpan ShortestTimeout = TimeSpan.FromMilliseconds(1);

    public async Task<ObtainedPage> GetAsync(
        ScrapeRequest request, ActionProgress progress, Deadline deadline, CancellationToken cancellationToken)
    {
        var query = PageQuery.Of(request, options.CurrentValue);

        return query is null
            ? await GetAloneAsync(request, progress, deadline, cancellationToken)
            : await GetSharedAsync(request, query, deadline, cancellationToken);
    }

    // Whatever has actions comes this way, since its page is of nobody else
    private async Task<ObtainedPage> GetAloneAsync(
        ScrapeRequest request, ActionProgress progress, Deadline deadline, CancellationToken cancellationToken)
    {
        if (request.Cache.MinAgeMs is not null) throw NotCached();

        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        try
        {
            var page = FetchAsync(request, progress, CacheStatus.Bypass, deadline, leaving.Token);

            return await HearOutAsync(page, deadline, cancellationToken);
        }
        finally
        {
            await leaving.CancelAsync();
        }
    }

    private async Task<ObtainedPage> GetSharedAsync(
        ScrapeRequest request, PageQuery query, Deadline deadline, CancellationToken cancellationToken)
    {
        var isStored = options.CurrentValue.Stores(request);
        var shared = request with
        {
            Url = query.Url
        };

        while (true)
        {
            var flight = flights.Join(
                query, isStored, token => ObtainAsync(shared, query, deadline, token), out var isOwn);

            try
            {
                var page = await HearOutAsync(flight.Page, deadline, cancellationToken);
                if (page.IsCutShort && !isOwn && !IsShortOfTime(deadline)) continue;

                await WaitUntilStoredAsync(flight.Settled, deadline);

                return page with
                {
                    Stored = flight.Settled
                };
            }
            catch (FlintException exception)
                when (!isOwn && exception.Error.Code is ErrorCode.Timeout && !deadline.HasPassed)
            {
                // Whoever started the flight had less time left, so this request goes on by itself
                cancellationToken.ThrowIfCancellationRequested();
            }
            finally
            {
                flights.Leave(query, flight);
            }
        }
    }

    // Or a request that ran out of time would be recorded without what was tried for it
    private async Task<ObtainedPage> HearOutAsync(
        Task<ObtainedPage> page, Deadline deadline, CancellationToken cancellationToken)
    {
        try
        {
            return await page.WaitAsync(deadline.Token);
        }
        catch (OperationCanceledException exception) when (deadline.HasPassed)
        {
            try
            {
                return await page.WaitAsync(LongestLastWord, clock.Provider, cancellationToken);
            }
            catch (TimeoutException)
            {
                throw exception;
            }
        }
    }

    /// <summary>Takes a page out of the cache that turned out to hold less than it should.</summary>
    public async Task ForgetAsync(ScrapeRequest request, ObtainedPage page, Deadline deadline)
    {
        if (PageQuery.Of(request, options.CurrentValue) is not { } query) return;

        await WaitUntilStoredAsync(RemoveAsync(), deadline);

        async Task RemoveAsync()
        {
            await page.Stored;
            await cache.RemoveAsync(query, page.Outcome.Page);
        }
    }

    private async Task WaitUntilStoredAsync(Task storing, Deadline deadline)
    {
        var share = deadline.Remaining * ShareOfStoreWait;
        var wait = TimeSpan.FromTicks(Math.Clamp(share.Ticks, 0, LongestStoreWait.Ticks));

        try
        {
            await storing.WaitAsync(wait, clock.Provider, deadline.Token);
        }
        catch (TimeoutException)
        {
            // The page is here, and storing goes on without its callers
        }
    }

    private async Task<ObtainedPage> ObtainAsync(
        ScrapeRequest request, PageQuery query, Deadline deadline, CancellationToken cancellationToken)
    {
        var cached = await cache.FindAsync(query, cancellationToken);
        if (cached is not null) return cached;
        if (query.MinAge is not null) throw NotCached();

        var status = query.ReadsCache
            ? CacheStatus.Miss
            : CacheStatus.Bypass;

        return await FetchAsync(request, new ActionProgress(), status, deadline, cancellationToken);
    }

    private async Task<ObtainedPage> FetchAsync(
        ScrapeRequest request, ActionProgress progress, CacheStatus status, Deadline deadline,
        CancellationToken cancellationToken)
    {
        var remaining = deadline.Remaining > ShortestTimeout
            ? deadline.Remaining
            : ShortestTimeout;

        var fetch = request.FetchWithin(remaining) with
        {
            Progress = progress
        };

        var outcome = await fetcher.FetchAsync(fetch, cancellationToken);

        return new ObtainedPage(outcome, status)
        {
            IsCutShort = IsShortOfTime(deadline) && outcome.Attempts is [.., { Outcome: not AttemptOutcome.Ok }]
        };
    }

    // Less is no time for another rung
    private static bool IsShortOfTime(Deadline deadline) => deadline.Remaining < LadderPlanner.LeastTime;

    private static FlintException NotCached() =>
        new(new FlintError(ErrorCode.NotCached, "No cached page has the age this request asks for."));
}
