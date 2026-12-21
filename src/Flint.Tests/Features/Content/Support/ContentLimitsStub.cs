using Flint.Features.Content;
using Microsoft.Extensions.Options;

namespace Flint.Tests.Features.Content.Support;

public sealed class ContentLimitsStub : IOptionsMonitor<ContentLimitsOptions>
{
    public ContentLimitsOptions CurrentValue { get; } = new();

    public ContentLimitsOptions Get(string? name) => CurrentValue;

    public IDisposable? OnChange(Action<ContentLimitsOptions, string?> listener) => null;
}
