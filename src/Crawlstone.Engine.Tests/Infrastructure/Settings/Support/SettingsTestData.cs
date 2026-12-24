using Bogus;

namespace Crawlstone.Engine.Tests.Infrastructure.Settings.Support;

public class SettingsTestData(Faker faker) : ITestData<SettingsTestData>
{
    // In the range of SampleOptions, away from its default of 250 and the two halves apart
    public TestValue<int> Delay { get; } =
        new TestValue<int>(faker.Random.Int(1_000, 29_999))
            .SetUpdated(faker.Random.Int(30_000, 60_000))
            .SetInvalid(faker.Random.Int(60_001, 90_000));

    public TestValue<string> Secret { get; } =
        new TestValue<string>($"sample-key-{faker.Random.AlphaNumeric(24)}")
            .SetUpdated($"sample-key-{faker.Random.AlphaNumeric(24)}")
            .SetInvalid($"{SampleOptionsValidation.RefusedPrefix}{faker.Random.AlphaNumeric(24)}");

    public string[] Hosts { get; } =
        [$"{faker.Random.AlphaNumeric(8)}.example", $"{faker.Random.AlphaNumeric(8)}.example"];

    public TestValue<string> Administrator { get; } =
        new TestValue<string>($"Anna Gruber {faker.Random.AlphaNumeric(6)}")
            .SetUpdated($"Max Moser {faker.Random.AlphaNumeric(6)}");

    public static SettingsTestData Create(Faker faker) => new(faker);
}
