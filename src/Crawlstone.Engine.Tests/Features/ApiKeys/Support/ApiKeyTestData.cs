using Bogus;

namespace Crawlstone.Engine.Tests.Features.ApiKeys.Support;

public class ApiKeyTestData(Faker faker) : ITestData<ApiKeyTestData>
{
    // With a suffix, since names are unique among the keys other tests left in the database
    public TestValue<string> Name { get; } =
        new TestValue<string>($"Letter service {faker.Random.AlphaNumeric(6)}")
            .SetUpdated($"Price monitor {faker.Random.AlphaNumeric(6)}")
            .SetInvalid(new string('n', 101));

    // Low enough to use up in a test, and dividers of a minute
    public TestValue<int> Limit { get; } =
        new TestValue<int>(faker.PickRandom(2, 3))
            .SetUpdated(faker.PickRandom(4, 5))
            .SetInvalid(100_001);

    public TestValue<string> Member { get; } =
        new TestValue<string>($"Anna Gruber {faker.Random.AlphaNumeric(6)}")
            .SetUpdated($"Max Moser {faker.Random.AlphaNumeric(6)}");

    public static ApiKeyTestData Create(Faker faker) => new(faker);
}
