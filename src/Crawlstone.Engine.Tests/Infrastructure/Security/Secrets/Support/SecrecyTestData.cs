using System.Text;
using Bogus;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;

// A secret per place it can stand in, all unique to the test
public class SecrecyTestData(Faker faker) : ITestData<SecrecyTestData>
{
    // Below a name that says it is one, such as `token`
    public string Token { get; } = Of(faker, "token");

    // Below a name nobody could know
    public string Unnamed { get; } = Of(faker, "unnamed");

    public string Header { get; } = Of(faker, "header");

    public string Cookie { get; } = Of(faker, "cookie");

    public string Typed { get; } = Of(faker, "typed");

    public string Script { get; } = Of(faker, "script");

    public string Webhook { get; } = Of(faker, "webhook");

    public string Password { get; } = Of(faker, "password");

    // How the password travels to a proxy, which no search for the password itself finds
    public string ProxyLogin => Convert.ToBase64String(Encoding.UTF8.GetBytes($"{ProxyUser}:{Password}"));

    public string ProxyUser { get; } = $"user-{faker.Random.AlphaNumeric(8)}";

    public string Setting { get; } = Of(faker, "setting");

    public string Name { get; } = $"Preisliste {faker.Random.AlphaNumeric(6)}";

    public string Query => $"?token={Token}&kunde={Unnamed}";

    public IReadOnlyList<string> All =>
        [Token, Unnamed, Header, Cookie, Typed, Script, Webhook, Password, ProxyLogin, Setting];

    public static SecrecyTestData Create(Faker faker) => new(faker);

    private static string Of(Faker faker, string place) => $"geheim-{place}-{faker.Random.AlphaNumeric(16)}";
}
