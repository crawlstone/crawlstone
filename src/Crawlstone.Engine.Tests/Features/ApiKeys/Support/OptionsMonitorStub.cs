using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Tests.Features.ApiKeys.Support;

// Options a test changes by hand
public sealed class OptionsMonitorStub<T>(T options) : IOptionsMonitor<T>
{
    private Action<T, string?>? _changed;

    public T CurrentValue { get; private set; } = options;

    public T Get(string? name) => CurrentValue;

    public IDisposable? OnChange(Action<T, string?> listener)
    {
        _changed += listener;
        return null;
    }

    public void Change(T options)
    {
        CurrentValue = options;
        _changed?.Invoke(options, null);
    }
}
