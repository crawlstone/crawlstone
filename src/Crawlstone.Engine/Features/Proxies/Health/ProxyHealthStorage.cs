using Crawlstone.Engine.Features.Proxies.Checking;
using Marten;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Features.Proxies.Health;

/// <summary>The health of all proxies in Postgres, where the instances count together.</summary>
public sealed class ProxyHealthStorage(
    IDocumentStore store, ProxyCatalog catalog, TimeProvider time, IOptionsMonitor<ProxiesOptions> options)
{
    // A test takes no longer, so two instances never run one each, and pages that fail all the time cost two a minute
    public static readonly TimeSpan TimeBetweenSuspicions = TimeSpan.FromSeconds(30);

    // From the claim to the end of the test; should this instance die over it, another one takes the test up after that
    private static readonly TimeSpan TimeOfClaim = TimeSpan.FromMinutes(2);

    // How long the tests of an import take at most for each that run at once
    private static readonly TimeSpan TimeOfTest = TimeSpan.FromSeconds(30);

    public async Task WriteAsync(
        IReadOnlyCollection<ProxyHealthChange> changes, CancellationToken cancellationToken)
    {
        await using var session = await OpenAsync(cancellationToken);
        var ids = changes.Select(change => change.Id).ToList();
        var stored = await session.LoadManyAsync<ProxyHealth>(cancellationToken, ids);
        var proxies = await session.LoadManyAsync<ProxyEndpoint>(cancellationToken, ids);

        var healthOf = stored.ToDictionary(health => health.Id);
        var existing = proxies.Select(proxy => proxy.Id).ToHashSet();
        var now = time.GetUtcNow();
        var current = options.CurrentValue;

        // A page can still end on a proxy that was removed meanwhile
        var sums = changes
            .Where(change => existing.Contains(change.Id))
            .Select(change => HealthOf(change.Id).Plus(change, current, now));

        session.StoreObjects(sums);
        await session.SaveChangesAsync(cancellationToken);
        catalog.Invalidate();

        ProxyHealth HealthOf(Guid id) => healthOf.GetValueOrDefault(id) ?? new ProxyHealth(id);
    }

    /// <summary>
    /// Notes with the session's changes that the proxies are to be tested, which outlives this instance and its queue.
    /// Only after the time they take here does another one look at them.
    /// </summary>
    public async Task OweTestsAsync(
        IDocumentSession session, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        if (options.CurrentValue.FindTestPage() is null) return;

        await session.LockHealthAsync(cancellationToken);
        var stored = await session.LoadManyAsync<ProxyHealth>(cancellationToken, ids);
        var healthOf = stored.ToDictionary(health => health.Id);
        var now = time.GetUtcNow();

        session.StoreObjects(ids.Select((id, place) => (healthOf.GetValueOrDefault(id) ?? new ProxyHealth(id)) with
        {
            TestOwedSince = now,
            TestDueAt = now + TimeOfClaim + TimeOfTest * (place / ProxyChecks.MostAtOnce)
        }));
    }

    /// <summary>Whether nobody has tested the proxy since it became new or different.</summary>
    public async Task<bool> IsOwedAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var health = await session.LoadAsync<ProxyHealth>(id, cancellationToken);

        return health?.TestOwedSince is not null;
    }

    /// <summary>
    /// The proxies, `most` of them, whose test nobody has run in time, such as after the end of the instance that was
    /// to. Only this instance takes them for the next two minutes.
    /// </summary>
    public async Task<IReadOnlyList<Guid>> TakeOwedAsync(int most, CancellationToken cancellationToken)
    {
        if (options.CurrentValue.FindTestPage() is null) return [];

        var now = time.GetUtcNow();
        await using var session = await OpenAsync(cancellationToken);
        var owed = await session
            .Query<ProxyHealth>()
            .Where(health => health.TestDueAt <= now)
            .OrderBy(health => health.TestDueAt)
            .Take(most)
            .ToListAsync(cancellationToken);

        session.StoreObjects(owed.Select(health => health with { TestDueAt = now + TimeOfClaim }));
        await session.SaveChangesAsync(cancellationToken);

        return [.. owed.Select(health => health.Id)];
    }

    /// <summary>
    /// The proxies whose rest is over, `most` of them, which only this instance tests now. The caller takes no more
    /// than it tests within two minutes, when others may take them. Without a test page all of them are simply back.
    /// </summary>
    public async Task<IReadOnlyList<Guid>> TakeRestedAsync(int most, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var hasTests = options.CurrentValue.FindTestPage() is not null;
        await using var session = await OpenAsync(cancellationToken);
        var rested = await session
            .Query<ProxyHealth>()
            .Where(health => health.RestUntil <= now)
            .OrderBy(health => health.RestUntil)
            .Take(hasTests ? most : int.MaxValue)
            .ToListAsync(cancellationToken);
        var ids = rested.Select(health => health.Id).ToList();
        var proxies = await session.LoadManyAsync<ProxyEndpoint>(cancellationToken, ids);

        // Removals did not always wait for a write under way, which could leave the health of a proxy that is gone
        var existing = proxies.Select(proxy => proxy.Id).ToHashSet();
        var kept = rested.Where(health => existing.Contains(health.Id)).ToList();
        session.DeleteObjects(rested.Except(kept));

        session.DeleteWhere<ProxyHostRest>(rest => rest.Until <= now);
        session.StoreObjects(kept.Select(Next));
        await session.SaveChangesAsync(cancellationToken);
        if (kept.Count > 0) catalog.Invalidate();

        return hasTests
            ? [.. kept.Select(health => health.Id)]
            : [];

        ProxyHealth Next(ProxyHealth health) =>
            health with
            {
                RestUntil = hasTests ? now + TimeOfClaim : null
            };
    }

    /// <summary>
    /// Whether this instance tests a proxy that is only suspected: not while it rests, nor soon after another such
    /// test, whichever instance ran it.
    /// </summary>
    public async Task<bool> TryTakeSuspectedAsync(Guid id, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        await using var session = await OpenAsync(cancellationToken);
        var proxy = await session.LoadAsync<ProxyEndpoint>(id, cancellationToken);
        if (proxy is null) return false;

        var known = await session.LoadAsync<ProxyHealth>(id, cancellationToken) ?? new ProxyHealth(id);
        if (known.IsResting || now - known.SuspectedAt < TimeBetweenSuspicions) return false;

        var suspected = known with
        {
            SuspectedAt = now
        };

        session.Store(suspected);
        await session.SaveChangesAsync(cancellationToken);

        return true;
    }

    /// <summary>
    /// The proxies, `most` of them, that failed the test of a suspicion and neither worked nor rested since, once
    /// another such test may run.
    /// </summary>
    public async Task<IReadOnlyList<Guid>> ListSuspectedAsync(int most, CancellationToken cancellationToken)
    {
        var due = time.GetUtcNow() - TimeBetweenSuspicions;
        await using var session = store.QuerySession();

        return await session
            .Query<ProxyHealth>()
            .Where(health => !health.RestUntil.HasValue && health.FailuresInARow > 0)
            .Where(health => health.LastCheck!.Passed == false && health.SuspectedAt <= due)
            .OrderBy(health => health.SuspectedAt)
            .Take(most)
            .Select(health => health.Id)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Ends a rest whose test said nothing about the proxy, but not one that began after `start`, the test's own; the
    /// next pages will show.
    /// </summary>
    public async Task EndRestAsync(
        Guid id, ProxyCheck check, DateTimeOffset start, CancellationToken cancellationToken)
    {
        await using var session = await OpenAsync(cancellationToken);
        var proxy = await session.LoadAsync<ProxyEndpoint>(id, cancellationToken);
        if (proxy is null) return;

        var known = await session.LoadAsync<ProxyHealth>(id, cancellationToken) ?? new ProxyHealth(id);
        var health = known.TestedFrom(start) with
        {
            RestUntil = start < known.RestingSince ? known.RestUntil : null,
            LastCheck = check
        };

        session.Store(health);
        await session.SaveChangesAsync(cancellationToken);
        catalog.Invalidate();
    }

    /// <summary>Drops the health of a proxy with the session's changes, and lets no write run beside them.</summary>
    public async Task DeleteAsync(IDocumentSession session, Guid id, CancellationToken cancellationToken)
    {
        await session.LockHealthAsync(cancellationToken);

        session.Delete<ProxyHealth>(id);
        session.DeleteWhere<ProxyHostRest>(rest => rest.ProxyId == id);
    }

    public async Task RestAtHostAsync(ProxyHostRest rest, CancellationToken cancellationToken)
    {
        await using var session = store.LightweightSession();
        session.Store(rest);
        await session.SaveChangesAsync(cancellationToken);
    }

    private async Task<IDocumentSession> OpenAsync(CancellationToken cancellationToken)
    {
        var session = store.LightweightSession();

        try
        {
            await session.BeginTransactionAsync(cancellationToken);
            await session.LockHealthAsync(cancellationToken);

            return session;
        }
        catch
        {
            await session.DisposeAsync();
            throw;
        }
    }
}
