using Crawlstone.Engine.Features.Content;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Tests.Features.Content.Support;

public sealed class ContentLimitsStub : IOptionsMonitor<ContentLimitsOptions>
{
    private Action<ContentLimitsOptions, string?>? _changed;

    public ContentLimitsOptions CurrentValue { get; private set; } = new();

    public ContentLimitsOptions Get(string? name) => CurrentValue;

    public IDisposable? OnChange(Action<ContentLimitsOptions, string?> listener)
    {
        _changed += listener;
        return null;
    }

    public void Change(ContentLimitsOptions limits)
    {
        CurrentValue = limits;
        _changed?.Invoke(limits, null);
    }
}
