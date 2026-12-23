namespace Crawlstone.Components.Ui.Overlays;

// The time a toast has left before it leaves by itself, which stands still from Pause to the next Start
internal sealed class ToastCountdown(TimeProvider time, TimeSpan duration, Action elapsed) : IDisposable
{
    private TimeSpan _remaining = duration;

    private long _startedAt;

    private ITimer? _timer;

    // A pause right as the time ran out leaves nothing, or a hair below it, which a timer cannot take
    private TimeSpan Remaining =>
        _remaining > TimeSpan.Zero
            ? _remaining
            : TimeSpan.Zero;

    public void Start()
    {
        _startedAt = time.GetTimestamp();
        _timer = time.CreateTimer(Elapse, state: null, Remaining, Timeout.InfiniteTimeSpan);
    }

    public void Pause()
    {
        _timer?.Dispose();
        _remaining -= time.GetElapsedTime(_startedAt);
    }

    private void Elapse(object? state) => elapsed();

    public void Dispose() => _timer?.Dispose();
}
