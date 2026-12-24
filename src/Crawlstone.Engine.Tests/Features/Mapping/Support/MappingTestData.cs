using Bogus;

namespace Crawlstone.Engine.Tests.Features.Mapping.Support;

public class MappingTestData(Faker faker) : ITestData<MappingTestData>
{
    public string Title { get; } = $"Preisliste {faker.Random.AlphaNumeric(6)}";

    public string Description { get; } = $"Holz aus Tirol {faker.Random.AlphaNumeric(8)}";

    public string Secret { get; } = $"geheim-{faker.Random.AlphaNumeric(12)}";

    public static MappingTestData Create(Faker faker) => new(faker);
}
