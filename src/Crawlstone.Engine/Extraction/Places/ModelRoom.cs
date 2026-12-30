using Crawlstone.Engine.Extraction.Options;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Extraction.Places;

/// <summary>
/// Bounds the pages of jobs that are fetched before a language model is free for them, as each stays in memory.
/// The pages of one owner's model get twice what they can have of the <see cref="ModelPlaces"/>.
/// A page holds its room from before its fetch until it has one of the <see cref="ModelPlaces"/>.
/// </summary>
public sealed class ModelRoom : IDisposable
{
    // So that the next page is mostly there when a place comes free
    private const int PagesPerPlace = 2;

    private readonly PlaceQueue _pages;

    // Apart, or the others, who may wait here, would leave them nothing
    private readonly PlaceQueue _pagesOfSlowHosts;

    private readonly OwnerQueues _pagesOfOwners;

    private readonly OwnerQueues _slowPagesOfOwners;

    private readonly IDisposable? _listening;

    public ModelRoom(IOptionsMonitor<LlmOptions> options)
    {
        var most = MostOf(options.CurrentValue);
        _pages = new PlaceQueue(most);
        _pagesOfSlowHosts = new PlaceQueue(most);
        _pagesOfOwners = new OwnerQueues(PartedOf(options.CurrentValue));
        _slowPagesOfOwners = new OwnerQueues(PartedOf(options.CurrentValue));
        _listening = options.OnChange(Apply);
    }

    /// <summary>
    /// How many pages have room.
    /// </summary>
    public int Held => _pages.Held + _pagesOfSlowHosts.Held;

    /// <summary>
    /// Waits for room, and holds it until the result is disposed.
    /// Call it with nothing in hand.
    /// </summary>
    public async Task<IDisposable> EnterAsync(string? owner, CancellationToken cancellationToken)
    {
        if (owner is null) return await _pages.EnterAsync(cancellationToken);

        var part = await _pagesOfOwners.Of(owner).EnterAsync(cancellationToken);

        return await HeldPlaces.WithAsync(part, () => _pages.EnterAsync(cancellationToken));
    }

    /// <summary>
    /// Room for a page that has the turn at a slow host and must not wait here, <c>null</c> when there is none.
    /// </summary>
    public IDisposable? TryEnterFromSlowHost(string? owner)
    {
        if (owner is null) return _pagesOfSlowHosts.TryEnter();
        if (_slowPagesOfOwners.Of(owner).TryEnter() is not { } part) return null;
        if (_pagesOfSlowHosts.TryEnter() is { } room) return new HeldPlaces(part, room);

        part.Dispose();
        return null;
    }

    /// <summary>
    /// Waits until <see cref="TryEnterFromSlowHost"/> may have room, and takes none.
    /// </summary>
    public async Task WaitForSlowHostAsync(string? owner, CancellationToken cancellationToken)
    {
        // One after the other: a page of another owner may need the room meanwhile
        if (owner is not null) (await _slowPagesOfOwners.Of(owner).EnterAsync(cancellationToken)).Dispose();

        using var room = await _pagesOfSlowHosts.EnterAsync(cancellationToken);
    }

    /// <summary>
    /// Room on top of the others, for a page that must not wait; only ever for a few.
    /// </summary>
    public IDisposable EnterAnyway() => _pages.EnterAnyway();

    private void Apply(LlmOptions options)
    {
        var most = MostOf(options);
        _pages.Resize(most);
        _pagesOfSlowHosts.Resize(most);
        _pagesOfOwners.Resize(PartedOf(options));
        _slowPagesOfOwners.Resize(PartedOf(options));
    }

    private static int MostOf(LlmOptions options) => PagesPerPlace * options.PagesOfJobs();

    // As the places of owners are a part of all, not of those for jobs
    private static int PartedOf(LlmOptions options) => PagesPerPlace * options.ConcurrentPages;

    public void Dispose() => _listening?.Dispose();
}
