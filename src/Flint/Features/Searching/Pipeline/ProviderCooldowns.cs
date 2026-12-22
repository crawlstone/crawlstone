using System.Collections.Concurrent;
using Flint.Features.Searching.Providers;
using Microsoft.Extensions.Options;

namespace Flint.Features.Searching.Pipeline;

/// <summary>The providers that rest on this instance after a rate limit or a refused key.</summary>
internal sealed class ProviderCooldowns : IDisposable
{
    private readonly ConcurrentDictionary<SearchProviderKind, Rest> _rests = new();

    private readonly IOptionsMonitor<SearchOptions> _options;

    private readonly TimeProvider _time;

    private readonly IDisposable? _changes;

    public ProviderCooldowns(IOptionsMonitor<SearchOptions> options, TimeProvider time)
    {
        _options = options;
        _time = time;

        // A new key or address is tried at once
        _changes = options.OnChange((_, _) => _rests.Clear());
    }

    public void Note(SearchProviderKind provider, SearchProviderException failure)
    {
        var rests = failure.Reason is SearchFailureReason.RateLimited or SearchFailureReason.Unauthorized;
        var pause = TimeSpan.FromSeconds(_options.CurrentValue.CooldownSeconds);
        if (!rests || pause <= TimeSpan.Zero) return;

        _rests[provider] = new(_time.GetUtcNow() + pause, failure.Message);
    }

    /// <summary>Why the provider rests, or null when it may be asked.</summary>
    public string? FindRest(SearchProviderKind provider) =>
        _rests.TryGetValue(provider, out var rest) && rest.Until > _time.GetUtcNow()
            ? rest.Why
            : null;

    public void Dispose() => _changes?.Dispose();

    private sealed record Rest(DateTimeOffset Until, string Why);
}
