using Bogus;

namespace Crawlstone.Engine.Tests.Features.Extraction.Support;

public class ExtractionTestData(Faker faker) : ITestData<ExtractionTestData>
{
    public string Key { get; } = $"fake-key-{faker.Random.AlphaNumeric(16)}";

    public string Model { get; } = $"model-{faker.Random.AlphaNumeric(6)}";

    public string Title { get; } = $"Preisliste {faker.Random.AlphaNumeric(6)}";

    public string Markdown { get; } = $"# Zirbenholz\n\nEin Brett kostet {faker.Random.Int(10, 99)} Euro.";

    public string Prompt { get; } = $"Preis von {faker.Random.AlphaNumeric(8)}";

    public string Summary { get; } = $"Eine Preisliste für Holz {faker.Random.AlphaNumeric(6)}.";

    public int Price { get; } = faker.Random.Int(10, 99);

    public static ExtractionTestData Create(Faker faker) => new(faker);
}
