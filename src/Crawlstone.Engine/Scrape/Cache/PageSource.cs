using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Scrape.Requests;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Scrape.Cache;

// Gets the page of a request: from the cache, from a fetch already under way, or from the site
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

    // The traffic of a fetch that several requests wait for counts for the one that started it
    public async Task<ObtainedPage> GetAsync(
        ScrapeRequest request, ActionProgress progress, Deadline deadline, CancellationToken cancellationToken,
        ProxyTraffic? traffic = null, Guid owner = default)
    {
        var counts = new FetchCounts(progress, traffic ?? new ProxyTraffic(), owner);
        var query = PageQuery.Of(request, options.CurrentValue);

        return query is null
            ? await GetAloneAsync(request, counts, deadline, cancellationToken)
            : await GetSharedAsync(request, query, counts, deadline, cancellationToken);
    }

    // Whatever has actions comes this way, since its page is of nobody else
    private async Task<ObtainedPage> GetAloneAsync(
        ScrapeRequest request, FetchCounts counts, Deadline deadline, CancellationToken cancellationToken)
    {
        if (request.Cache.IsAlone) throw NotCached();

        // Awaited to its very end, so that no action begins once the request has its answer
        using var ending = new Deadline(deadline.Remaining + LongestLastWord, clock, cancellationToken);

        return await FetchAsync(request, counts, CacheStatus.Bypass, deadline, ending.Token);
    }

    private async Task<ObtainedPage> GetSharedAsync(
        ScrapeRequest request, PageQuery query, FetchCounts counts, Deadline deadline,
        CancellationToken cancellationToken)
    {
        var isStored = options.CurrentValue.Stores(request);
        var shared = request with
        {
            Url = query.Url
        };

        var wanted = new PageFlightRequest(
            query, isStored, deadline, token => ObtainAsync(shared, query, counts, deadline, token));

        while (true)
        {
            var flight = flights.Join(wanted, out var isOwn);

            try
            {
                var page = isOwn
                    ? await HearOutAsync(flight.Page, deadline, cancellationToken)
                    : await flight.Page.WaitAsync(deadline.Token);
                if (page.IsCutShort && !isOwn && !IsShortOfTime(deadline)) continue;

                await WaitUntilStoredAsync(flight.Settled, deadline);

                return page with
                {
                    Stored = flight.Settled
                };
            }
            catch (CrawlstoneException exception)
                when (!isOwn && IsForLackOfTime(exception, flight, deadline) && !deadline.HasPassed)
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

    // Or a request out of time is recorded without its attempts; one that only joined can't wait for another's end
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

    // Takes a page out of the cache that turned out to hold less than it should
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
        catch (Exception exception) when (exception is TimeoutException || deadline.HasPassed)
        {
            // The page is here, and storing goes on without its callers
        }
    }

    private async Task<ObtainedPage> ObtainAsync(
        ScrapeRequest request, PageQuery query, FetchCounts counts, Deadline deadline,
        CancellationToken cancellationToken)
    {
        var cached = await cache.FindAsync(query, cancellationToken);
        if (cached is not null) return cached;
        if (query.MinAge is not null) throw NotCached();

        var status = query.ReadsCache
            ? CacheStatus.Miss
            : CacheStatus.Bypass;

        // Without actions, so the progress of the request stays its own
        counts = counts with
        {
            Progress = new ActionProgress()
        };

        return await FetchAsync(request, counts, status, deadline, cancellationToken);
    }

    private async Task<ObtainedPage> FetchAsync(
        ScrapeRequest request, FetchCounts counts, CacheStatus status, Deadline deadline,
        CancellationToken cancellationToken)
    {
        var remaining = deadline.Remaining > ShortestTimeout
            ? deadline.Remaining
            : ShortestTimeout;

        var fetch = request.FetchWithin(remaining) with
        {
            Progress = counts.Progress,
            Traffic = counts.Traffic,
            Owner = counts.Owner
        };

        var outcome = await fetcher.FetchAsync(fetch, cancellationToken);

        return new ObtainedPage(outcome, status)
        {
            IsCutShort = IsShortOfTime(deadline) && outcome.Attempts is [.., { Outcome: not AttemptOutcome.Ok }]
        };
    }

    // The next rung may have brought the page, had there been time for it, as this caller must have
    private static bool IsForLackOfTime(CrawlstoneException exception, PageFlight flight, Deadline deadline) =>
        exception.Error.Code is ErrorCode.Timeout
        || (exception is FetchException { Attempts.Count: > 0 }
            && IsShortOfTime(flight.Deadline)
            && !IsShortOfTime(deadline));

    // Less is no time for another rung
    private static bool IsShortOfTime(Deadline deadline) => deadline.Remaining < LadderPlanner.LeastTime;

    private static CrawlstoneException NotCached() =>
        new(new CrawlstoneError(ErrorCode.NotCached, "No cached page has the age this request asks for."));

    // What a fetch adds to while it runs, and whose it is
    private sealed record FetchCounts(ActionProgress Progress, ProxyTraffic Traffic, Guid Owner);
}
