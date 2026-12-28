using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Proxies.Health;
using Crawlstone.Engine.Proxies.Options;
using Crawlstone.Engine.Proxies.Storage;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Proxies.Checks;

/// <summary>
/// Tests proxies: at once for a member, in the background when they are new, rested or suspected.
/// </summary>
public sealed class ProxyChecks(
    ProxyStorage storage, ProxyHealthLog log, ProxyHealthWriter writer, ProxyHealthStorage health,
    IProxyTester tester, ProxyTestability testability, TimeProvider time, IOptionsMonitor<ProxiesOptions> options)
{
    /// <summary>
    /// How many background tests run at the same time, so that thousands of dead proxies take minutes, not hours.
    /// </summary>
    public const int MostAtOnce = 50;

    // These are through within the time of a claim, although each test takes up to half a minute
    private const int MostClaimed = 2 * MostAtOnce;

    private readonly ProxyCheckQueue _waiting = new();

    /// <summary>
    /// The proxies to test in the background, as they come in.
    /// Each one goes to <see cref="RunWaitingAsync"/>.
    /// </summary>
    public IAsyncEnumerable<WaitingCheck> WaitingAsync(CancellationToken cancellationToken) =>
        _waiting.ReadAsync(cancellationToken);

    /// <summary>
    /// Queues the test of a proxy that is new or changed.
    /// Nothing is queued while the settings name no test page.
    /// </summary>
    public void Enqueue(Guid id) => Enqueue([id], ProxyCheckReason.Changed);

    /// <summary>
    /// Queues the tests of imported proxies behind all others.
    /// </summary>
    public void EnqueueImported(IEnumerable<Guid> ids) => Enqueue(ids, ProxyCheckReason.Imported);

    /// <summary>
    /// Has the background test whether the proxy fails, which then counts like a failed page.
    /// </summary>
    public void Suspect(Guid id) => Enqueue([id], ProxyCheckReason.Suspected);

    /// <summary>
    /// Queues the test of proxies whose rest is over, as many as can be tested soon.
    /// </summary>
    public async Task EnqueueRestedAsync(CancellationToken cancellationToken)
    {
        var rested = await health.TakeRestedAsync(CountRoom(), cancellationToken);
        Enqueue(rested, ProxyCheckReason.Rested);
    }

    /// <summary>
    /// Queues the tests that an instance still owed when it ended.
    /// </summary>
    public async Task EnqueueOwedAsync(CancellationToken cancellationToken)
    {
        var owed = await health.TakeOwedAsync(CountRoom(), cancellationToken);
        Enqueue(owed, ProxyCheckReason.Owed);
    }

    /// <summary>
    /// Queues another test of the proxies that failed the test of a suspicion.
    /// </summary>
    public async Task EnqueueSuspectedAsync(CancellationToken cancellationToken)
    {
        // So a dead proxy comes to its rest without a page for each failure
        var suspected = await health.ListSuspectedAsync(CountRoom(), cancellationToken);
        Enqueue(suspected, ProxyCheckReason.Suspected);
    }

    private int CountRoom() => Math.Max(0, MostClaimed - _waiting.CountAhead());

    private void Enqueue(IEnumerable<Guid> ids, ProxyCheckReason reason)
    {
        if (options.CurrentValue.FindTestPage() is null) return;

        foreach (var id in ids)
        {
            _waiting.Add(id, reason);
        }
    }

    /// <summary>
    /// Runs the queued test of a proxy, unless nothing asks for it any more.
    /// </summary>
    public async Task RunWaitingAsync(WaitingCheck check, CancellationToken cancellationToken)
    {
        try
        {
            // A suspected proxy that rests or was just tested is left out, as is an owed test another instance ran
            if (check.IsSuspicion && !await health.TryTakeSuspectedAsync(check.Id, cancellationToken)) return;
            if (check.IsOwed && !await health.IsOwedAsync(check.Id, cancellationToken)) return;

            await TestAsync(check, cancellationToken);
        }
        finally
        {
            // One that stayed known would never be tested again
            _waiting.Release(check.Id);
        }
    }

    /// <summary>
    /// Tests a proxy now, rests or wakes it by the outcome, and returns what the test found.
    /// </summary>
    public async Task<ProxyTest> RunAsync(Guid id, CancellationToken cancellationToken)
    {
        _waiting.Begin(id);

        try
        {
            return await TestAsync(new WaitingCheck(id, IsSuspicion: false, IsOwed: false), cancellationToken);
        }
        finally
        {
            _waiting.Release(id);
        }
    }

    private async Task<ProxyTest> TestAsync(WaitingCheck asked, CancellationToken cancellationToken)
    {
        if (options.CurrentValue.FindTestPage() is not { } page) throw NoTestPage();

        var start = time.GetUtcNow();
        var proxy = await storage.FindAsync(asked.Id, cancellationToken) ?? throw ProxyStorage.NotFound();
        var test = await tester.TestAsync(proxy, page, cancellationToken);
        testability.Note(asked.Id, page, test.Outcome);
        await RecordAsync(asked, test, start, cancellationToken);

        return test;
    }

    private async Task RecordAsync(
        WaitingCheck asked, ProxyTest test, DateTimeOffset start, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var hasPassed = test.Outcome is ProxyTestOutcome.Passed;
        var isUnknown = test.Outcome is ProxyTestOutcome.Unknown;
        var check = new ProxyCheck(now, isUnknown ? null : hasPassed, test.Message, test.Duration);

        if (isUnknown)
        {
            await health.EndRestAsync(asked.Id, check, start, cancellationToken);
            return;
        }

        var isWrongPassword = test.Outcome is ProxyTestOutcome.WrongPassword;
        var change = hasPassed
            ? ProxyHealthChange.Success(asked.Id, now)
            : ProxyHealthChange.Failure(asked.Id, now, test.Message, isWrongPassword);

        var tested = change with
        {
            Check = check,
            TestedSince = start,
            IsCertain = !hasPassed && !asked.IsSuspicion
        };

        log.Add(tested);
        await writer.FlushAsync(cancellationToken);
    }

    private static CrawlstoneException NoTestPage() =>
        new(new CrawlstoneError(ErrorCode.InvalidRequest, "There is no test page in the settings of the proxies."));
}
