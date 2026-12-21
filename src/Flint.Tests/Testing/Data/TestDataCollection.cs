using Bogus;
using Flint.Tests.Components.Ui.DataDisplay.Support;
using Flint.Tests.Components.Ui.Forms.Support;
using Flint.Tests.Components.Ui.Foundations.Support;
using Flint.Tests.Components.Ui.Navigation.Support;
using Flint.Tests.Components.Ui.Overlays.Support;
using Flint.Tests.Components.Ui.Primitives.Support;

namespace Flint.Tests.Testing.Data;

// One property per component group; every test base exposes it as `Data { get; } = new(TestFaker.ForCurrentTest())`
public class TestDataCollection(Faker faker)
{
    public FoundationsTestData Foundations { get; } = new(faker);

    public FormsTestData Forms { get; } = new(faker);

    public NavigationTestData Navigation { get; } = new(faker);

    public DataDisplayTestData DataDisplay { get; } = new(faker);

    public OverlaysTestData Overlays { get; } = new(faker);

    public PrimitivesTestData Primitives { get; } = new(faker);
}
