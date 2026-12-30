using Crawlstone.Engine.Extraction.Options;
using Crawlstone.Engine.Infrastructure.Errors;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Extraction.Places;

/// <summary>
/// Bounds the pages a model reads at once to <c>Llm:ConcurrentPages</c>; jobs get at most half, but at least one.
/// Of both parts, those whose model has an owner get at most an eighth of all for each owner.
/// Wait for a place with nothing in hand that another page needs, and wait only for the model while holding one.
/// </summary>
public sealed class ModelPlaces : IDisposable
{
    // Nobody knows when a place comes free; a model takes about this long for a page
    private static readonly TimeSpan RetryAfter = TimeSpan.FromSeconds(10);

    // Of the scrapes callers wait for
    private const int WaitingPerPlace = 2;

    private readonly PlaceQueue _places;

    private readonly PlaceQueue _shareOfJobs;

    private readonly OwnerQueues _callersOfOwners;

    private readonly OwnerQueues _jobsOfOwners;

    private readonly IOptionsMonitor<LlmOptions> _options;

    private readonly IDisposable? _listening;

    private int _callersWaiting;

    public ModelPlaces(IOptionsMonitor<LlmOptions> options)
    {
        _options = options;
        _places = new PlaceQueue(options.CurrentValue.ConcurrentPages);
        _shareOfJobs = new PlaceQueue(options.CurrentValue.PagesOfJobs());
        _callersOfOwners = new OwnerQueues(options.CurrentValue.ConcurrentPages);
        _jobsOfOwners = new OwnerQueues(options.CurrentValue.ConcurrentPages);
        _listening = options.OnChange(Apply);
    }

    /// <summary>
    /// How many pages have a place.
    /// </summary>
    public int Held => _places.Held;

    /// <summary>
    /// How many pages of jobs have a place or are next to get one.
    /// </summary>
    public int HeldByJobs => _shareOfJobs.Held;

    /// <summary>
    /// How many scrapes that callers wait for stand in everybody's line for a place.
    /// </summary>
    public int CallersWaiting => Volatile.Read(ref _callersWaiting);

    /// <summary>
    /// Throws <c>rate_limited</c> when so many callers wait for the owner's model that one more would wait in vain.
    /// </summary>
    public void EnsureRoom(string? owner)
    {
        if (FindRefusal(owner) is { } refusal) throw refusal;
    }

    /// <summary>
    /// The exception <see cref="EnsureRoom"/> would throw, <c>null</c> while there is room.
    /// </summary>
    public CrawlstoneException? FindRefusal(string? owner)
    {
        var isOwnersLineFull = owner is not null
            && _callersOfOwners.Of(owner).Waiting >= WaitingPerPlace * _callersOfOwners.Most;
        var isLineFull = CallersWaiting >= WaitingPerPlace * _options.CurrentValue.ConcurrentPages;
        if (!isOwnersLineFull && !isLineFull) return null;

        return new CrawlstoneException(new CrawlstoneError(
            ErrorCode.RateLimited, "Too many pages are waiting for the language model already. Try again in a moment.")
        {
            RetryAfter = RetryAfter
        });
    }

    /// <summary>
    /// Waits for a place, the longest waiting first, and holds it until the result is disposed.
    /// </summary>
    public async Task<IDisposable> EnterAsync(string? owner, CancellationToken cancellationToken)
    {
        if (owner is null) return await EnterLineAsync(cancellationToken);

        var part = await _callersOfOwners.Of(owner).EnterAsync(cancellationToken);

        return await HeldPlaces.WithAsync(part, () => EnterLineAsync(cancellationToken));
    }

    /// <summary>
    /// Waits for a place for a page of a job, which queues among the jobs first, and holds it until disposed.
    /// </summary>
    public async Task<IDisposable> EnterForJobAsync(string? owner, CancellationToken cancellationToken)
    {
        if (owner is null) return await EnterLineOfJobsAsync(cancellationToken);

        var part = await _jobsOfOwners.Of(owner).EnterAsync(cancellationToken);

        return await HeldPlaces.WithAsync(part, () => EnterLineOfJobsAsync(cancellationToken));
    }

    private async Task<IDisposable> EnterLineAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _callersWaiting);

        try
        {
            return await _places.EnterAsync(cancellationToken);
        }
        finally
        {
            Interlocked.Decrement(ref _callersWaiting);
        }
    }

    private async Task<IDisposable> EnterLineOfJobsAsync(CancellationToken cancellationToken)
    {
        var share = await _shareOfJobs.EnterAsync(cancellationToken);

        return await HeldPlaces.WithAsync(share, () => _places.EnterAsync(cancellationToken));
    }

    // The queues stay the same ones, so who has a place or waits counts against the new limits
    private void Apply(LlmOptions options)
    {
        _places.Resize(options.ConcurrentPages);
        _shareOfJobs.Resize(options.PagesOfJobs());
        _callersOfOwners.Resize(options.ConcurrentPages);
        _jobsOfOwners.Resize(options.ConcurrentPages);
    }

    public void Dispose() => _listening?.Dispose();
}
