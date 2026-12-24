using Bogus;
using Crawlstone.Tests.Testing.Design.DataDisplay;
using Crawlstone.Tests.Testing.Design.Overlays;

namespace Crawlstone.Tests.Testing.Data;

// Of<T> for a slice's data; every test base exposes it as `Data { get; } = new(TestFaker.ForCurrentTest())`
public class TestDataCollection(Faker faker)
{
    private readonly Dictionary<Type, object> _slices = [];

    public DataDisplayTestData DataDisplay { get; } = new(faker);

    public OverlaysTestData Overlays { get; } = new(faker);

    // A slice's own data, drawn once per test, so a new slice leaves this file alone
    public T Of<T>() where T : class, ITestData<T>
    {
        if (_slices.TryGetValue(typeof(T), out var known)) return (T)known;

        var data = T.Create(faker);
        _slices[typeof(T)] = data;

        return data;
    }
}
