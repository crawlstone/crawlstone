namespace Crawlstone.Engine.Features.Fetching.Gateway;

/// <summary>Cancels its token once nothing has moved for a while, or with the token it was given.</summary>
internal sealed class IdleWatch : IDisposable
{
    private readonly TimeSpan _limit;

    private readonly ITimer _timer;

    private readonly CancellationTokenSource _source;

    public IdleWatch(TimeSpan limit, NetworkClock clock, CancellationToken cancellationToken)
    {
        _limit = limit;
        _source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _timer = clock.Provider.CreateTimer(_ => Stop(), null, limit, Timeout.InfiniteTimeSpan);
    }

    public CancellationToken Token => _source.Token;

    public void Touch() => _timer.Change(_limit, Timeout.InfiniteTimeSpan);

    public void Stop()
    {
        try
        {
            _source.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // The connection ended while the timer fired
        }
    }

    public void Dispose()
    {
        _timer.Dispose();
        _source.Dispose();
    }
}
