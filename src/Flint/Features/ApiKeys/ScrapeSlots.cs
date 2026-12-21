using System.Threading.RateLimiting;
using Flint.Infrastructure.Errors;
using Microsoft.Extensions.Options;

namespace Flint.Features.ApiKeys;

/// <summary>Bounds the scrapes callers wait for: `Limits:ConcurrentScrapes` run, `Limits:QueuedScrapes` wait.</summary>
public sealed class ScrapeSlots : IDisposable
{
    // Nobody knows when a slot comes free; a direct scrape takes about this long
    private static readonly TimeSpan RetryAfter = TimeSpan.FromSeconds(5);

    private readonly IDisposable? _listening;

    private volatile Slots _slots;

    public ScrapeSlots(IOptionsMonitor<LimitsOptions> limits)
    {
        _slots = Slots.Of(limits.CurrentValue);
        _listening = limits.OnChange(Apply);
    }

    /// <summary>
    /// Waits for a slot, the longest waiting first, and holds it until the result is disposed. The token carries the
    /// request's own timeout, so waiting counts against it. Throws `rate_limited` when the queue is full.
    /// </summary>
    public async Task<IDisposable> EnterAsync(CancellationToken cancellationToken)
    {
        var lease = await _slots.Limiter.AcquireAsync(permitCount: 1, cancellationToken);
        if (lease.IsAcquired) return lease;

        lease.Dispose();
        throw QueueIsFull();
    }

    // Who runs or waits stays with the old limiter, so for a moment more than the new limit can run
    private void Apply(LimitsOptions limits)
    {
        if (!_slots.IsFor(limits)) _slots = Slots.Of(limits);
    }

    private static FlintException QueueIsFull() =>
        new(new FlintError(ErrorCode.RateLimited, "Too many scrapes are waiting already. Try again in a moment.")
        {
            RetryAfter = RetryAfter
        });

    public void Dispose() => _listening?.Dispose();

    private sealed record Slots(int Running, int Waiting, ConcurrencyLimiter Limiter)
    {
        public static Slots Of(LimitsOptions limits)
        {
            var options = new ConcurrencyLimiterOptions
            {
                PermitLimit = limits.ConcurrentScrapes,
                QueueLimit = limits.QueuedScrapes,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst
            };

            return new Slots(options.PermitLimit, options.QueueLimit, new ConcurrencyLimiter(options));
        }

        public bool IsFor(LimitsOptions limits) =>
            Running == limits.ConcurrentScrapes && Waiting == limits.QueuedScrapes;
    }
}
