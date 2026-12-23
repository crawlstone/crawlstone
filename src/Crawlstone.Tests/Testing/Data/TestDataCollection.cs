using Bogus;
using Crawlstone.Tests.Components.Ui.DataDisplay.Support;
using Crawlstone.Tests.Components.Ui.Forms.Support;
using Crawlstone.Tests.Components.Ui.Foundations.Support;
using Crawlstone.Tests.Components.Ui.Navigation.Support;
using Crawlstone.Tests.Components.Ui.Overlays.Support;
using Crawlstone.Tests.Components.Ui.Primitives.Support;

namespace Crawlstone.Tests.Testing.Data;

// One property per component group, Of<T> for a slice's data; every test base exposes it as `Data { get; } = new(TestFaker.ForCurrentTest())`
public class TestDataCollection(Faker faker)
{
    private readonly Dictionary<Type, object> _slices = [];

    public FoundationsTestData Foundations { get; } = new(faker);

    public FormsTestData Forms { get; } = new(faker);

    public NavigationTestData Navigation { get; } = new(faker);

    public DataDisplayTestData DataDisplay { get; } = new(faker);

    public OverlaysTestData Overlays { get; } = new(faker);

    public PrimitivesTestData Primitives { get; } = new(faker);

    // A slice's own data, drawn once per test, so a new slice leaves this file alone
    public T Of<T>() where T : class, ITestData<T>
    {
        if (_slices.TryGetValue(typeof(T), out var known)) return (T)known;

        var data = T.Create(faker);
        _slices[typeof(T)] = data;

        return data;
    }
}
