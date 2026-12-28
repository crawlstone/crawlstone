using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Testing.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Infrastructure.Http;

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

    [Theory]
    [InlineData("/api/v1/scrape", "text/plain")]
    [InlineData("/api/v1/search", "application/xml")]
    [InlineData("/api/v1/scrape", null)]
    public async Task Given_A_Content_Type_The_Route_Does_Not_Take_It_Is_Unsupported(string url, string? contentType)
    {
        // Arrange
        var key = await Host.Services
            .GetRequiredService<ApiKeyAdministration>()
            .IssueAsync(new IssueApiKey($"{url} {contentType}"), new(CallerKind.User, null, "Anna Gruber"), Ct);

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.ConfigureHttpContext(context =>
            {
                context.Request.Method = "POST";
                context.Request.Path = url;
                context.Request.ContentType = contentType;
                context.Request.ContentLength = 2;
                context.Request.Body = new MemoryStream("{}"u8.ToArray());
            });
            scenario.WithBearer(key.Secret);
            scenario.IgnoreStatusCode();
        });

        // Assert
        result.Context.Response.StatusCode.Should().Be(415);
        var body = await result.ReadAsTextAsync();
        body.Should().Contain("\"code\":\"invalid_request\"");
        body.Should().Contain("\"status\":415");
    }

    [Theory]
    [InlineData("PUT", "/api/v1/scrape", "POST")]
    [InlineData("POST", "/api/v1/jobs/0197f0a0-0000-7000-8000-000000000000", "DELETE, GET")]
    public async Task Given_A_Method_No_Route_Takes_The_Answer_Names_Those_It_Does(
        string method, string url, string allowed)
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
            scenario.StatusCodeShouldBe(405);
        });

        // Assert
        result.Context.Response.Headers.Allow.ToString().Should().Be(allowed);
    }
}
