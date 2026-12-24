using Bogus;

namespace Crawlstone.Engine.Tests.Infrastructure.Urls.Support;

public class UrlTestData(Faker faker) : ITestData<UrlTestData>
{
    public static UrlTestData Create(Faker faker) => new(faker);

    // Drawn anew on each call, but from the test's seed, so a failing run repeats
    public IEnumerable<string> Pick(IReadOnlyList<string> pieces) =>
        faker.Make(faker.Random.Int(1, 12), () => faker.PickRandom(pieces.ToArray()));
}
