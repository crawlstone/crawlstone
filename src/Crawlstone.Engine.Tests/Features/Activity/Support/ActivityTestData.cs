using Bogus;

namespace Crawlstone.Engine.Tests.Features.Activity.Support;

public class ActivityTestData(Faker faker) : ITestData<ActivityTestData>
{
    public TestValue<Uri> Page { get; } =
        new TestValue<Uri>(new Uri($"https://shop.example/{faker.Random.AlphaNumeric(8)}?page=2"));

    public string KeyName { get; } = $"Price monitor {faker.Random.AlphaNumeric(6)}";

    public string Warning { get; } = faker.PickRandom("The Markdown was cut.", "No element matches.");

    public string LongPath { get; } = faker.Random.AlphaNumeric(4_000);

    // 3,000 characters of random labels, which an index cannot pack
    public string LongHost { get; } = string.Join('.', Enumerable.Range(0, 50).Select(_ => faker.Random.AlphaNumeric(59)));

    public static ActivityTestData Create(Faker faker) => new(faker);
}
