using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Features.Extraction.Places;

/// <summary>
/// Bounds the pages of jobs that are fetched for a language model before one is free for them, as each stays in memory
/// until then. A page has its room from before its fetch until it has one of the `ModelPlaces`.
/// </summary>
public sealed class ModelRoom : IDisposable
{
    // So that the next page is mostly there when a place comes free
    private const int PagesPerPlace = 2;

    private readonly PlaceQueue _pages;

    // Apart, or the others, who may wait here, would leave them nothing
    private readonly PlaceQueue _pagesOfSlowHosts;

    private readonly IDisposable? _listening;

    public ModelRoom(IOptionsMonitor<LlmOptions> options)
    {
        var most = MostOf(options.CurrentValue);
        _pages = new PlaceQueue(most);
        _pagesOfSlowHosts = new PlaceQueue(most);
        _listening = options.OnChange(Apply);
    }

    /// <summary>How many pages have room.</summary>
    public int Held => _pages.Held + _pagesOfSlowHosts.Held;

    /// <summary>Waits for room, and holds it until the result is disposed. Only with nothing in hand.</summary>
    public Task<IDisposable> EnterAsync(CancellationToken cancellationToken) => _pages.EnterAsync(cancellationToken);

    /// <summary>For a page with the turn at a slow host, which must not wait here; null without room.</summary>
    public IDisposable? TryEnterFromSlowHost() => _pagesOfSlowHosts.TryEnter();

    /// <summary>
    /// Waits until `TryEnterFromSlowHost` may have room, and takes none: the turn at the host can be far away.
    /// </summary>
    public async Task WaitForSlowHostAsync(CancellationToken cancellationToken)
    {
        using var room = await _pagesOfSlowHosts.EnterAsync(cancellationToken);
    }

    /// <summary>For a page that must not wait, of which there are only ever a few.</summary>
    public IDisposable EnterAnyway() => _pages.EnterAnyway();

    private void Apply(LlmOptions options)
    {
        var most = MostOf(options);
        _pages.Resize(most);
        _pagesOfSlowHosts.Resize(most);
    }

    private static int MostOf(LlmOptions options) => PagesPerPlace * options.PagesOfJobs();

    public void Dispose() => _listening?.Dispose();
}
