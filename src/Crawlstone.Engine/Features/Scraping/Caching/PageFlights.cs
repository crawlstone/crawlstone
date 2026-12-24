namespace Crawlstone.Engine.Features.Scraping.Caching;

/// <summary>Lets equal queries that run at the same time share one fetch, so ten callers visit a site once.</summary>
internal sealed class PageFlights(PageCache cache)
{
    private readonly Lock _changing = new();

    private readonly Dictionary<PageQuery, PageFlight> _flights = [];

    /// <summary>
    /// Joins the flight of the query or starts it with `obtain`, whose token is cancelled once nobody waits any more.
    /// The caller leaves the flight in any case.
    /// </summary>
    public PageFlight Join(
        PageQuery query, bool isStored, Func<CancellationToken, Task<ObtainedPage>> obtain, out bool isStarted)
    {
        lock (_changing)
        {
            isStarted = !_flights.TryGetValue(query, out var flight) || !flight.CanBeJoined;
            if (isStarted) flight = _flights[query] = new PageFlight();

            flight!.Join(isStored);
            if (isStarted) Start(query, flight, obtain);

            return flight;
        }
    }

    public void Leave(PageQuery query, PageFlight flight)
    {
        lock (_changing)
        {
            if (!flight.Leave() || flight.Page.IsCompleted) return;

            Remove(query, flight);
        }

        flight.Abandon();
    }

    // On the pool, so none of it runs under the lock
    private void Start(PageQuery query, PageFlight flight, Func<CancellationToken, Task<ObtainedPage>> obtain)
    {
        var page = Task.Run(() => obtain(flight.Token));
        var settled = Task.Run(() => SettleAsync(query, flight, page));
        flight.Start(page, settled);
    }

    // The flight stays until its page is stored, so whoever comes next finds one or the other
    private async Task SettleAsync(PageQuery query, PageFlight flight, Task<ObtainedPage> page)
    {
        try
        {
            var obtained = await page;
            var isStored = obtained.Cache is not CacheStatus.Hit && IsStored(query, flight);
            if (isStored) await cache.StoreAsync(query, obtained.Outcome);
        }
        catch (Exception)
        {
            // Whoever waits for the page gets its failure
        }
        finally
        {
            lock (_changing) Remove(query, flight);
        }
    }

    // One that isn't stored takes nobody else from here on, who might have wanted it stored
    private bool IsStored(PageQuery query, PageFlight flight)
    {
        lock (_changing)
        {
            if (!flight.IsStored) Remove(query, flight);

            return flight.IsStored;
        }
    }

    private void Remove(PageQuery query, PageFlight flight)
    {
        if (_flights.TryGetValue(query, out var current) && current == flight) _flights.Remove(query);
    }
}
