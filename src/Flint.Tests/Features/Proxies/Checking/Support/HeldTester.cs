using Flint.Features.Proxies;
using Flint.Features.Proxies.Checking;

namespace Flint.Tests.Features.Proxies.Checking.Support;

// Holds every test until it is released, and counts those under way
public sealed class HeldTester(int expected) : IProxyTester
{
    private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private int _running;

    // Completes with the expected number of tests at the same time
    public Task Reached => _reached.Task;

    public int Running => Volatile.Read(ref _running);

    public async Task<ProxyTest> TestAsync(ProxyEndpoint proxy, Uri page, CancellationToken cancellationToken)
    {
        if (Interlocked.Increment(ref _running) == expected) _reached.TrySetResult();
        await _released.Task.WaitAsync(cancellationToken);

        return new ProxyTest(ProxyTestOutcome.Passed, "The test page answered", TimeSpan.Zero);
    }

    public void Release() => _released.TrySetResult();
}
