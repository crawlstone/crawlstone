using Crawlstone.Engine.Proxies;
using Crawlstone.Engine.Proxies.Checks;
using Crawlstone.Engine.Proxies.ValueObjects;
using Crawlstone.Engine.Tests.Proxies.Checks.Support;

namespace Crawlstone.Engine.Tests.Proxies.Checks.Support;

// Holds every test until it is released, and counts those that began
public sealed class HeldTester(int expected) : IProxyTester
{
    private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private int _started;

    // Completes with the expected number of tests at the same time
    public Task Reached => _reached.Task;

    public int Started => Volatile.Read(ref _started);

    public ProxyTestOutcome Outcome { get; init; } = ProxyTestOutcome.Passed;

    public async Task<ProxyTest> TestAsync(ProxyEndpoint proxy, Uri page, CancellationToken cancellationToken)
    {
        if (Interlocked.Increment(ref _started) == expected) _reached.TrySetResult();
        await _released.Task.WaitAsync(cancellationToken);

        return new ProxyTest(Outcome, "What the test found", TimeSpan.Zero);
    }

    public void Release() => _released.TrySetResult();

    // Ends every test like a fault of Crawlstone's own
    public void Fail() => _released.TrySetException(new InvalidOperationException("The test broke"));
}
