using Crawlstone.Engine.Features.Fetching.Browsing;
using Microsoft.Extensions.Logging;

namespace Crawlstone.Engine.Tests.Features.Fetching.Support;

// Hears when the pool gives a Chrome up, which it only tells its log
internal sealed class RetirementLog : ILogger<BrowserPool>
{
    private readonly TaskCompletionSource _retired = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task Retired => _retired.Task;

    public bool IsEnabled(LogLevel logLevel) => true;

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public void Log<TState>(
        LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (eventId.Name == "LogRetired") _retired.TrySetResult();
    }
}
