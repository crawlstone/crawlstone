using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Tests.Features.ApiKeys.Support;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;

namespace Crawlstone.Tests.Features.ApiKeys;

// Where a key counts for nothing, the fake admin of Development still passes
[Collection(nameof(AppTestCollection))]
public class ApiKeyAuthenticationTests(AppFixture fixture) : TestBase(fixture)
{
    [Fact]
    public async Task Given_X_Api_Key_On_The_Compat_Facade_It_Counts_For_Nothing()
    {
        // Arrange
        var issued = await IssueAsync();

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(CallerEndpoints.CompatWithoutPolicy);
            scenario.WithKeyHeader(issued.Secret);
        });

        // Assert
        var caller = await JsonOfAsync(result);
        caller.GetProperty("kind").GetString().Should().Be("user");
    }

    private Task<IssuedApiKey> IssueAsync()
    {
        var key = Data.Of<ApiKeyTestData>();
        var member = new Caller(CallerKind.User, null, key.Member);

        return Host.Services
            .GetRequiredService<ApiKeyAdministration>()
            .IssueAsync(new IssueApiKey(key.Name), member, Ct);
    }

    private static async Task<JsonElement> JsonOfAsync(IScenarioResult result)
    {
        var text = await result.ReadAsTextAsync();
        return JsonDocument.Parse(text).RootElement;
    }
}
