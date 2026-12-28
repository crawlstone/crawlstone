using System.Collections;
using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;

// Everything a host logs at any level, with what an exporter gets too: exceptions, fields and scopes
public sealed class FullLog : ILoggerProvider, ISupportExternalScope
{
    private readonly ConcurrentQueue<string> _lines = [];

    private IExternalScopeProvider _scopes = new LoggerExternalScopeProvider();

    public IReadOnlyList<string> Lines => [.. _lines];

    public string Text => string.Join(Environment.NewLine, _lines);

    public void Register(IServiceCollection services) =>
        services.AddLogging(logging => logging
            .AddProvider(this)
            .AddFilter<FullLog>(null, LogLevel.Trace));

    public ILogger CreateLogger(string categoryName) => new Category(this, categoryName);

    public void SetScopeProvider(IExternalScopeProvider scopeProvider) => _scopes = scopeProvider;

    private void Write<TState>(string category, LogLevel level, TState state, string message, Exception? exception)
    {
        var scopes = new List<string>();
        _scopes.ForEachScope((scope, texts) => texts.Add(TextOf(scope)), scopes);

        _lines.Enqueue($"{level} {category}: {message} {TextOf(state)} {exception} {string.Join(' ', scopes)}");
    }

    // A state is a list of fields, and so are most scopes
    private static string TextOf(object? state) =>
        state is IEnumerable fields and not string
            ? $"{state} {string.Join(' ', fields.Cast<object?>())}"
            : $"{state}";

    public void Dispose()
    {
    }

    private sealed class Category(FullLog log, string name) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => log._scopes.Push(state);

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            log.Write(name, logLevel, state, formatter(state, exception), exception);
    }
}
