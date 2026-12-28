using System.Text.Json;
using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Endpoints;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Tests.Components.ApiKeys.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.ApiKeys;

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

    [Fact]
    public async Task Given_No_Key_The_Fake_Admin_Of_Development_Does_Not_Help()
    {
        // Act & Assert
        await Host.Scenario(scenario =>
        {
            scenario.Get.Url(GetMeEndpoint.Route);
            scenario.StatusCodeShouldBe(401);
        });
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
