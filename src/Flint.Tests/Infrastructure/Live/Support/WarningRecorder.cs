using Microsoft.Extensions.Logging;

namespace Flint.Tests.Infrastructure.Live.Support;

// The first exception a logger is given, for a test that waits for a failure to be logged
public sealed class WarningRecorder<T> : ILogger<T>
{
    private readonly TaskCompletionSource<Exception> _warned =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<Exception> Warned => _warned.Task;

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (logLevel == LogLevel.Warning && exception is not null) _warned.TrySetResult(exception);
    }
}
