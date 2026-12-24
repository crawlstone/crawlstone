using Bogus;
using Crawlstone.Engine.Features.Proxies;

namespace Crawlstone.Engine.Tests.Features.Proxies.Support;

public class ProxyTestData(Faker faker) : ITestData<ProxyTestData>
{
    // Names unique to the test, since no two proxies share host, port and user
    public TestValue<ProxyDetails> Details { get; } =
        new TestValue<ProxyDetails>(Of(faker, "one", "AT"))
            .SetUpdated(Of(faker, "two", "DE"));

    // With what a URL or a list could trip over
    public TestValue<string> Password { get; } =
        new TestValue<string>($"p:w@{faker.Random.AlphaNumeric(12)}%")
            .SetUpdated($"q;x{faker.Random.AlphaNumeric(12)}");

    public string User { get; } = $"user-{faker.Random.AlphaNumeric(8)}";

    public string Host { get; } = $"site-{faker.Random.AlphaNumeric(8)}.test".ToLowerInvariant();

    public string Member { get; } = $"Anna Gruber {faker.Random.AlphaNumeric(6)}";

    public static ProxyTestData Create(Faker faker) => new(faker);

    private static ProxyDetails Of(Faker faker, string name, string country) =>
        new(ProxyScheme.Http, $"{name}-{faker.Random.AlphaNumeric(8)}.test".ToLowerInvariant(), 8080)
        {
            Label = $"Proxy {name}",
            Country = country,
            Note = "From the test"
        };
}
