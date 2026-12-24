using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Tests.Testing.Options;

// Options a unit test sets by hand; what it changes on the value applies at once, as a changed setting would
public sealed class FixedOptions<T>(T value) : IOptionsMonitor<T>, IOptions<T> where T : class
{
    public T Value { get; } = value;

    public T CurrentValue => Value;

    public T Get(string? name) => Value;

    public IDisposable? OnChange(Action<T, string?> listener) => null;
}
