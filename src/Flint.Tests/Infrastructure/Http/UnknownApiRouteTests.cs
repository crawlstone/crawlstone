using Flint.Features.ApiKeys;
using Flint.Infrastructure.Callers;
using Flint.Tests.Features.ApiKeys.Support;
using Flint.Tests.Testing.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Infrastructure.Http;

[Collection(nameof(AppTestCollection))]
public class UnknownApiRouteTests(AppFixture fixture) : TestBase(fixture)
{
    [Theory]
    [InlineData("POST", "/api/v1/nothing", 404, "not_found")]
    [InlineData("GET", "/api/v1/nothing", 404, "not_found")]
    [InlineData("DELETE", "/api", 404, "not_found")]
    [InlineData("GET", "/api/v1/scrape", 405, "method_not_allowed")]
    public async Task Given_An_Unknown_Request_It_Is_A_Problem(string method, string url, int status, string code)
    {
        // Arrange
        var key = await Host.Services
            .GetRequiredService<ApiKeyAdministration>()
            .IssueAsync(new IssueApiKey($"{method} {url}"), new(CallerKind.User, null, "Anna Gruber"), Ct);

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.ConfigureHttpContext(context =>
            {
                context.Request.Method = method;
                context.Request.Path = url;
            });
            scenario.WithBearer(key.Secret);
            scenario.StatusCodeShouldBe(status);
        });

        // Assert
        result.Context.Response.ContentType.Should().StartWith("application/problem+json");
        var body = await result.ReadAsTextAsync();
        body.Should().Contain($"\"code\":\"{code}\"");
    }
}
