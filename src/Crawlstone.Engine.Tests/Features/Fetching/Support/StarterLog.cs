using Crawlstone.Engine.Features.Fetching.Browsing;
using Microsoft.Extensions.Logging;

namespace Crawlstone.Engine.Tests.Features.Fetching.Support;

// What the start of Chrome warned of
internal sealed class StarterLog : ILogger<ChromeStarter>
{
    public List<string> Warnings { get; } = [];

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (logLevel == LogLevel.Warning) Warnings.Add(formatter(state, exception));
    }
}
