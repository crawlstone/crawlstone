using Bogus;

namespace Crawlstone.Tests.Security.Support;

public class SignInTestData(Faker faker) : ITestData<SignInTestData>
{
    public TestValue<string> Name { get; } =
        new TestValue<string>($"anna{faker.Random.AlphaNumeric(6)}")
            .SetInvalid("");

    public TestValue<string> Password { get; } =
        new TestValue<string>(faker.Random.AlphaNumeric(16))
            .SetUpdated(faker.Random.AlphaNumeric(17))
            .SetInvalid(faker.Random.AlphaNumeric(11));

    // The addresses of one customer of a network, who have a limit of tries together
    public string Customer { get; } = $"2001:{faker.Random.Hexadecimal(4, "")}:{faker.Random.Hexadecimal(4, "")}";

    public string Network => $"{Customer}:1";

    public static SignInTestData Create(Faker faker) => new(faker);
}
