using Bogus;

namespace Crawlstone.Engine.Tests.Features.Searching.Support;

public class SearchingTestData(Faker faker) : ITestData<SearchingTestData>
{
    // Unique, so the shared SearXNG of a fixture tells the tests apart
    public string Query { get; } = $"zirbenholz {faker.Random.AlphaNumeric(10)}";

    public string Title { get; } = $"Preisliste {faker.Random.AlphaNumeric(6)}";

    public string Text { get; } = $"Holz aus Tirol {faker.Random.AlphaNumeric(8)}";

    public string Key { get; } = $"fake-key-{faker.Random.AlphaNumeric(16)}";

    public static SearchingTestData Create(Faker faker) => new(faker);
}
