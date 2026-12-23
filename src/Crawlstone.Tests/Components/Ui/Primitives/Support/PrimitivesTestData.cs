using Bogus;

namespace Crawlstone.Tests.Components.Ui.Primitives.Support;

public class PrimitivesTestData(Faker faker)
{
    private static readonly string[] Words =
    [
        "Jobs",
        "Crawls",
        "Documents",
        "Members",
        "Reports",
        "Settings",
        "Proxies",
        "Limits"
    ];

    private static readonly string[] Labels =
    [
        "Job details",
        "Document sections",
        "Proxy pages"
    ];

    // What the owner is called: the tabs' and the trail's name, the table's label and its one row
    public string OwnerLabel { get; } = faker.PickRandom(Labels);

    // Three parts of distinct names; the middle one is the part a test wraps or toggles
    public IReadOnlyList<string> PartNames { get; } = [.. faker.PickRandom(Words, 3)];

    // Five parts of distinct names, for the tests that reorder them
    public IReadOnlyList<string> FivePartNames { get; } = [.. faker.PickRandom(Words, 5)];

    // A hundred parts of distinct names, numbered so their order reads at a glance
    public IReadOnlyList<string> ManyPartNames { get; } =
        [.. Enumerable.Range(1, 100).Select(number => $"{faker.PickRandom(Words)} {number:000}")];
}
