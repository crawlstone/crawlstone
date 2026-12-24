namespace Crawlstone.Engine.Infrastructure.Hosting;

/// <summary>Counts the API requests under way, which a stop waits for.</summary>
public sealed class RunningRequests
{
    private readonly Lock _changing = new();

    private readonly TaskCompletionSource _ended = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private int _count;

    private bool _isStopping;

    /// <summary>Counts one more until the result is disposed; null once the host stops.</summary>
    public IDisposable? TryBegin()
    {
        lock (_changing)
        {
            if (_isStopping) return null;

            _count++;
        }

        return new Request(this);
    }

    /// <summary>Counts no further request and ends with the last that is under way.</summary>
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
