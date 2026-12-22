using Flint.Features.Proxies.Health;
using Flint.Infrastructure.Errors;
using Microsoft.Extensions.Options;

namespace Flint.Features.Proxies.Checking;

/// <summary>Tests proxies: at once for a member, in the background when they are new, rested or suspected.</summary>
public sealed class ProxyChecks(
    ProxyStorage storage, ProxyHealthLog log, ProxyHealthWriter writer, ProxyHealthStorage health,
    IProxyTester tester, TimeProvider time, IOptionsMonitor<ProxiesOptions> options)
{
    /// <summary>How many tests run at the same time: thousands of dead proxies take minutes, not hours.</summary>
    public const int MostAtOnce = 50;

    // These are through within the time of a claim, although each test takes up to half a minute
    private const int MostClaimed = 2 * MostAtOnce;

    private readonly ProxyCheckQueue _waiting = new();

    /// <summary>The proxies to test in the background, as they come in. Each one goes to `RunWaitingAsync`.</summary>
    public IAsyncEnumerable<WaitingCheck> WaitingAsync(CancellationToken cancellationToken) =>
        _waiting.ReadAsync(cancellationToken);

    /// <summary>Leaves a proxy that is new or changed to the background, without a test page to nobody.</summary>
    public void Enqueue(Guid id) => Enqueue([id], ProxyCheckReason.Changed);

    /// <summary>Leaves them to the background behind all others, since there can be thousands.</summary>
    public void EnqueueImported(IEnumerable<Guid> ids) => Enqueue(ids, ProxyCheckReason.Imported);

    /// <summary>Has the background find out whether the proxy fails, unless it rests or a test is due.</summary>
    public void Suspect(Guid id) => Enqueue([id], ProxyCheckReason.Suspected);

    /// <summary>Queues the test of proxies whose rest is over, as many as can be tested soon.</summary>
    public async Task EnqueueRestedAsync(CancellationToken cancellationToken)
    {
        var room = Math.Max(0, MostClaimed - _waiting.CountAhead());
        var rested = await health.TakeRestedAsync(room, cancellationToken);
        Enqueue(rested, ProxyCheckReason.Rested);
    }

    private void Enqueue(IEnumerable<Guid> ids, ProxyCheckReason reason)
    {
        if (options.CurrentValue.FindTestPage() is null) return;

        foreach (var id in ids)
        {
            _waiting.Add(id, reason);
        }
    }

    /// <summary>Tests a proxy whose turn it is, unless it was only suspected and rests by now.</summary>
    public async Task RunWaitingAsync(WaitingCheck check, CancellationToken cancellationToken)
    {
        try
        {
            if (check.IsSuspicion && await health.IsRestingAsync(check.Id, cancellationToken)) return;

            await TestAsync(check.Id, cancellationToken);
        }
        finally
        {
            // One that stayed known would never be tested again
            _waiting.Release(check.Id);
        }
    }

    /// <summary>Tests a proxy now, rests or wakes it by the outcome, and tells it.</summary>
    public async Task<ProxyTest> RunAsync(Guid id, CancellationToken cancellationToken)
    {
        _waiting.Begin(id);

        try
        {
            return await TestAsync(id, cancellationToken);
        }
        finally
        {
            _waiting.Release(id);
        }
    }

    private async Task<ProxyTest> TestAsync(Guid id, CancellationToken cancellationToken)
    {
        if (options.CurrentValue.FindTestPage() is not { } page) throw NoTestPage();

        var start = time.GetUtcNow();
        var proxy = await storage.FindAsync(id, cancellationToken) ?? throw ProxyStorage.NotFound();
        var test = await tester.TestAsync(proxy, page, cancellationToken);
        await RecordAsync(id, test, start, cancellationToken);

        return test;
    }

    private async Task RecordAsync(Guid id, ProxyTest test, DateTimeOffset start, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var hasPassed = test.Outcome is ProxyTestOutcome.Passed;
        var isUnknown = test.Outcome is ProxyTestOutcome.Unknown;
        var check = new ProxyCheck(now, isUnknown ? null : hasPassed, test.Message, test.Duration);

        if (isUnknown)
        {
            await health.EndRestAsync(id, check, start, cancellationToken);
            return;
        }

        var isWrongPassword = test.Outcome is ProxyTestOutcome.WrongPassword;
        var change = hasPassed
            ? ProxyHealthChange.Success(id, now)
            : ProxyHealthChange.Failure(id, now, test.Message, isWrongPassword);

        var tested = change with
        {
            Check = check,
            TestedSince = start
        };

        log.Add(tested);
        await writer.FlushAsync(cancellationToken);
    }

    private static FlintException NoTestPage() =>
        new(new FlintError(ErrorCode.InvalidRequest, "There is no test page in the settings of the proxies."));
}
