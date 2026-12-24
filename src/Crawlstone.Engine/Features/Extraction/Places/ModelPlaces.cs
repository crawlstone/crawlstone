using Crawlstone.Engine.Infrastructure.Errors;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Features.Extraction.Places;

/// <summary>
/// Bounds the pages a language model reads at once: `Llm:ConcurrentPages`, of which those of jobs get half. A model can
/// take minutes, so nobody waits here with anything in hand that another page needs, and whoever has a place waits for
/// nothing but the model.
/// </summary>
public sealed class ModelPlaces : IDisposable
{
    // Nobody knows when a place comes free; a model takes about this long for a page
    private static readonly TimeSpan RetryAfter = TimeSpan.FromSeconds(10);

    // Of the scrapes callers wait for
    private const int WaitingPerPlace = 2;

    private readonly PlaceQueue _places;

    private readonly PlaceQueue _shareOfJobs;

    private readonly IOptionsMonitor<LlmOptions> _options;

    private readonly IDisposable? _listening;

    private int _callersWaiting;

    public ModelPlaces(IOptionsMonitor<LlmOptions> options)
    {
        _options = options;
        _places = new PlaceQueue(options.CurrentValue.ConcurrentPages);
        _shareOfJobs = new PlaceQueue(options.CurrentValue.PagesOfJobs());
        _listening = options.OnChange(Apply);
    }

    /// <summary>How many pages have a place.</summary>
    public int Held => _places.Held;

    /// <summary>How many pages of jobs have a place or are next to get one.</summary>
    public int HeldByJobs => _shareOfJobs.Held;

    /// <summary>How many scrapes that callers wait for have none yet.</summary>
    public int CallersWaiting => Volatile.Read(ref _callersWaiting);

    /// <summary>Throws `rate_limited` when so many callers wait for a model that one more would wait in vain.</summary>
    public void EnsureRoom()
    {
        if (FindRefusal() is { } refusal) throw refusal;
    }

    /// <summary>The same as an answer; null while there is room.</summary>
    public CrawlstoneException? FindRefusal()
    {
        if (CallersWaiting < WaitingPerPlace * _options.CurrentValue.ConcurrentPages) return null;

        return new CrawlstoneException(new CrawlstoneError(
            ErrorCode.RateLimited, "Too many pages are waiting for the language model already. Try again in a moment.")
        {
            RetryAfter = RetryAfter
        });
    }

    /// <summary>Waits for a place, the longest waiting first, and holds it until the result is disposed.</summary>
    public async Task<IDisposable> EnterAsync(CancellationToken cancellationToken)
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

    /// <summary>The same for a page of a job, which waits among those of jobs first.</summary>
    public async Task<IDisposable> EnterForJobAsync(CancellationToken cancellationToken)
    {
        var share = await _shareOfJobs.EnterAsync(cancellationToken);

        try
        {
            var place = await _places.EnterAsync(cancellationToken);

            return new PlaceOfJob(place, share);
        }
        catch
        {
            share.Dispose();
            throw;
        }
    }

    // The queues stay the same ones, so who has a place or waits counts against the new limits
    private void Apply(LlmOptions options)
    {
        _places.Resize(options.ConcurrentPages);
        _shareOfJobs.Resize(options.PagesOfJobs());
    }

    public void Dispose() => _listening?.Dispose();

    private sealed class PlaceOfJob(IDisposable place, IDisposable share) : IDisposable
    {
        public void Dispose()
        {
            place.Dispose();
            share.Dispose();
        }
    }
}
