using Marten;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Features.Fetching.Ladder;

/// <summary>Remembers which rung a host needs, so its next page starts there.</summary>
internal sealed class HostProfiles(IDocumentStore store, TimeProvider time, IOptionsMonitor<FetchingOptions> options)
{
    // So a host that needs no browser any more is noticed
    private const int FreshStart = 20;

    private const int CountedHosts = 5_000;

    private readonly ExpiringCache<StartCount> _starts = new(CountedHosts, time);

    private TimeSpan Lifetime => TimeSpan.FromHours(options.CurrentValue.RememberRungHours);

    public async Task<HostMemory> FindAsync(Uri url, CancellationToken cancellationToken)
    {
        if (Lifetime == TimeSpan.Zero) return HostMemory.None;

        var host = HostOf(url);
        await using var session = store.QuerySession();
        var profile = await session.LoadAsync<HostProfile>(host, cancellationToken);
        if (profile is null || profile.Until <= time.GetUtcNow()) return HostMemory.None;

        return new HostMemory(true, IsFreshStart(host) ? null : profile.Rung);
    }

    /// <summary>
    /// Learns from the attempts of a fetch that is over: which rung brought the page where a cheaper one was refused
    /// or got nothing. A timeout teaches nothing, it may have been a slow moment or a long download.
    /// </summary>
    public async Task LearnAsync(
        Uri url, HostMemory memory, IReadOnlyList<LadderStep> steps, CancellationToken cancellationToken)
    {
        // A file among the pages of a host says nothing about them
        if (Lifetime == TimeSpan.Zero || steps.Any(step => step.Result is StepResult.Download)) return;

        var fine = steps[^1] is { Result: StepResult.Ok } last ? last.Rung : (FetchRung?)null;

        if (fine > steps[0].Rung && steps.Any(IsLesson))
            await StoreAsync(HostOf(url), fine.Value, cancellationToken);
        else if (memory.IsKnown && (fine is FetchRung.Http || (memory.Start is { } start && fine != start)))
            await RemoveAsync(HostOf(url), cancellationToken);
    }

    private static bool IsLesson(LadderStep step) =>
        step.Result is StepResult.Blocked or StepResult.BlockedFile
            or StepResult.Empty or StepResult.NeedsScript or StepResult.Broken;

    private bool IsFreshStart(string host)
    {
        var count = _starts.Find(host) ?? new StartCount();
        _starts.Store(host, count, time.GetUtcNow() + Lifetime);

        return count.Increment() % FreshStart == 0;
    }

    private async Task StoreAsync(string host, FetchRung rung, CancellationToken cancellationToken)
    {
        var profile = new HostProfile
        {
            Id = host,
            Rung = rung,
            Until = time.GetUtcNow() + Lifetime
        };

        await using var session = store.LightweightSession();
        session.Store(profile);
        await session.SaveChangesAsync(cancellationToken);
    }

    private async Task RemoveAsync(string host, CancellationToken cancellationToken)
    {
        await using var session = store.LightweightSession();
        session.Delete<HostProfile>(host);
        await session.SaveChangesAsync(cancellationToken);
    }

    private static string HostOf(Uri url) => url.IdnHost.TrimEnd('.').ToLowerInvariant();

    private sealed class StartCount
    {
        private int _value;

        public int Increment() => Interlocked.Increment(ref _value);
    }
}
