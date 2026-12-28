namespace Crawlstone.Engine.Infrastructure.Shutdown;

/// <summary>
/// Counts the API requests under way, which a stop waits for.
/// </summary>
public sealed class RunningRequests
{
    private readonly Lock _changing = new();

    private readonly TaskCompletionSource _ended = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private int _count;

    private bool _isStopping;

    /// <summary>
    /// Counts one more request until the result is disposed.
    /// </summary>
    /// <returns>The handle that ends the count, or <c>null</c> once the host stops.</returns>
    public IDisposable? TryBegin()
    {
        lock (_changing)
        {
            if (_isStopping) return null;

            _count++;
        }

        return new Request(this);
    }

    /// <summary>
    /// Counts no further request; the task ends with the last one that is under way.
    /// </summary>
    public Task DrainAsync()
    {
        lock (_changing)
        {
            _isStopping = true;
            if (_count == 0) _ended.TrySetResult();
        }

        return _ended.Task;
    }

    private void End()
    {
        lock (_changing)
        {
            _count--;
            if (_isStopping && _count == 0) _ended.TrySetResult();
        }
    }

    private sealed class Request(RunningRequests all) : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0) all.End();
        }
    }
}
