using Bogus;

namespace Crawlstone.Engine.Tests.Features.Jobs.Support;

public class JobsTestData(Faker faker) : ITestData<JobsTestData>
{
    public string KeyName { get; } = $"Letter service {faker.Random.AlphaNumeric(6)}";

    public string OtherKeyName { get; } = $"Price monitor {faker.Random.AlphaNumeric(6)}";

    public string Member { get; } = $"Anna Gruber {faker.Random.AlphaNumeric(6)}";

    public string Secret { get; } = $"geheim-{faker.Random.AlphaNumeric(12)}";

    public string IdempotencyKey { get; } = faker.Random.AlphaNumeric(20);

    public string Text { get; } = $"Zirbenholz {faker.Random.AlphaNumeric(8)}";

    public int Seed { get; } = faker.Random.Int();

    public static JobsTestData Create(Faker faker) => new(faker);
}
