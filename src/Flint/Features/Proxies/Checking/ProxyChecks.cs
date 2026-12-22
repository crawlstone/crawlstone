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

    /// <summary>The proxies to test in the background, as they come in.</summary>
    public IAsyncEnumerable<Guid> WaitingAsync(CancellationToken cancellationToken) =>
        _waiting.ReadAsync(cancellationToken);

    /// <summary>Leaves a proxy to the background, without a test page to nobody.</summary>
    public void Enqueue(Guid id) => Enqueue([id], isImported: false);

    /// <summary>Leaves them to the background behind all others, since there can be thousands.</summary>
    public void EnqueueImported(IEnumerable<Guid> ids) => Enqueue(ids, isImported: true);

    /// <summary>Queues the test of proxies whose rest is over, as many as can be tested soon.</summary>
    public async Task EnqueueRestedAsync(CancellationToken cancellationToken)
    {
        var room = Math.Max(0, MostClaimed - _waiting.CountAhead());
        var rested = await health.TakeRestedAsync(room, cancellationToken);
        Enqueue(rested, isImported: false);
    }

    private void Enqueue(IEnumerable<Guid> ids, bool isImported)
    {
        if (options.CurrentValue.FindTestPage() is null) return;

        foreach (var id in ids)
        {
            _waiting.Add(id, isImported);
        }
    }

    /// <summary>Tests a proxy now, rests or wakes it by the outcome, and tells it.</summary>
    public async Task<ProxyTest> RunAsync(Guid id, CancellationToken cancellationToken)
    {
        if (options.CurrentValue.FindTestPage() is not { } page) throw NoTestPage();

        var proxy = await storage.FindAsync(id, cancellationToken) ?? throw ProxyStorage.NotFound();
        var test = await tester.TestAsync(proxy, page, cancellationToken);
        await RecordAsync(id, test, cancellationToken);

        return test;
    }

    private async Task RecordAsync(Guid id, ProxyTest test, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var hasPassed = test.Outcome is ProxyTestOutcome.Passed;
        var isUnknown = test.Outcome is ProxyTestOutcome.Unknown;
        var check = new ProxyCheck(now, isUnknown ? null : hasPassed, test.Message, test.Duration);

        if (isUnknown)
        {
            await health.EndRestAsync(id, check, cancellationToken);
            return;
        }

        var isWrongPassword = test.Outcome is ProxyTestOutcome.WrongPassword;
        var change = hasPassed
            ? ProxyHealthChange.Success(id, now)
            : ProxyHealthChange.Failure(id, now, test.Message, isWrongPassword);

        log.Add(change with { Check = check });
        await writer.FlushAsync(cancellationToken);
    }

    private static FlintException NoTestPage() =>
        new(new FlintError(ErrorCode.InvalidRequest, "There is no test page in the settings of the proxies."));
}
