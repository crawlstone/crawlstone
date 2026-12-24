using System.Collections.Concurrent;
using System.Net.Http.Headers;
using Crawlstone.Engine.Features.Searching.Providers;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Features.Searching.Pipeline;

/// <summary>The providers that rest on this instance after a rate limit or a refused key.</summary>
internal sealed class ProviderCooldowns : IDisposable
{
    // For a 429 that doesn't say how long
    private static readonly TimeSpan Throttled = TimeSpan.FromSeconds(5);

    private static readonly TimeSpan Longest = TimeSpan.FromDays(1);

    private readonly ConcurrentDictionary<SearchProviderKind, Rest> _rests = new();
    private readonly IOptionsMonitor<SearchOptions> _options;
    private readonly TimeProvider _time;
    private readonly IDisposable? _changes;
    private int _settings;

    public ProviderCooldowns(IOptionsMonitor<SearchOptions> options, TimeProvider time)
    {
        _options = options;
        _time = time;
        // A new key or address is tried at once
        _changes = options.OnChange((_, _) => Interlocked.Increment(ref _settings));
    }

    /// <summary>Which settings are in force; a call takes it before it starts.</summary>
    public int Settings => Volatile.Read(ref _settings);

    /// <summary>Rests the provider, unless the call was made with settings that are gone.</summary>
    public void Note(SearchProviderKind provider, SearchProviderException failure, int settings)
    {
        var pause = PauseAfter(failure);
        if (pause <= TimeSpan.Zero) return;

        _rests[provider] = new(_time.GetUtcNow() + pause, failure.Message, settings);
    }

    /// <summary>The provider's rest as it is now, for whoever finds out whether it still has a reason.</summary>
    public object? RestOf(SearchProviderKind provider) => _rests.GetValueOrDefault(provider);

    /// <summary>Ends that rest and no other: a newer one may have begun since.</summary>
    public void End(SearchProviderKind provider, object? rest)
    {
        if (rest is Rest ended) _rests.TryRemove(new(provider, ended));
    }

    /// <summary>Why the provider rests, or null when it may be asked.</summary>
    public string? FindRest(SearchProviderKind provider) =>
        _rests.TryGetValue(provider, out var rest) && rest.Settings == Settings && rest.Until > _time.GetUtcNow()
            ? rest.Why
            : null;

    public void Dispose() => _changes?.Dispose();

    private TimeSpan PauseAfter(SearchProviderException failure)
    {
        if (failure.IsThrottled) return AskedBy(failure.RetryAfter);

        var rests = failure.Reason is SearchFailureReason.RateLimited or SearchFailureReason.Unauthorized;
        return rests
            ? TimeSpan.FromSeconds(_options.CurrentValue.CooldownSeconds)
            : TimeSpan.Zero;
    }

    private TimeSpan AskedBy(RetryConditionHeaderValue? retryAfter)
    {
        var asked = retryAfter?.Delta ?? retryAfter?.Date - _time.GetUtcNow() ?? Throttled;
        return asked < Longest
            ? asked
            : Longest;
    }

    private sealed record Rest(DateTimeOffset Until, string Why, int Settings);
}
