using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Authentication;

// A key opens the API, whether or not a route says so itself
[Collection(nameof(ProductionTestCollection))]
public class SchemeSeparationTests(ProductionFixture fixture) : TestBase(fixture)
{
    private ApiKeyTestData Key => Data.Of<ApiKeyTestData>();

    [Theory]
    [InlineData(CallerEndpoints.Api)]
    [InlineData(CallerEndpoints.ApiWithoutPolicy)]
    [InlineData(CallerEndpoints.CompatWithoutPolicy)]
    public async Task Given_A_Key_The_Api_Knows_Its_Caller(string url)
    {
        // Arrange
        var issued = await IssueAsync();

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(url);
            scenario.WithBearer(issued.Secret);
        });

        // Assert
        var caller = await result.ReadAsTextAsync();
        caller.Should().Contain("\"kind\":\"apiKey\"");
        caller.Should().Contain($"\"keyId\":\"{issued.Id}\"");
        caller.Should().Contain($"\"name\":\"{issued.Name}\"");
    }

    [Fact]
    public async Task Given_A_Key_An_Unknown_Api_Route_Is_Not_Found()
    {
        // Arrange
        var issued = await IssueAsync();

        // Act & Assert
        await Host.Scenario(scenario =>
        {
            scenario.Get.Url("/api/v1/no-such-route");
            scenario.WithBearer(issued.Secret);
            scenario.StatusCodeShouldBe(404);
        });
    }

    private Task<IssuedApiKey> IssueAsync()
    {
        var member = new Caller(CallerKind.User, null, Key.Member);

        return Host.Services
            .GetRequiredService<ApiKeyAdministration>()
            .IssueAsync(new IssueApiKey(Key.Name), member, Ct);
    }
}
