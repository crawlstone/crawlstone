using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Crawlstone.Tests.Testing.Conventions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Security;

[Collection(nameof(AppTestCollection))]
public class EndpointPolicyTests(AppFixture fixture) : TestBase(fixture)
{
    private static readonly PathString[] ApiPaths = ["/api", "/v0", "/v1", "/v2", "/files", "/openapi"];

    // In Development the fake admin passes a route without a policy, so a forgotten one would show in production only
    [Fact]
    public void Every_Api_Endpoint_Names_The_Key_Policy_Or_Is_Open()
    {
        // Act
        var forgotten = Host.Services
            .GetRequiredService<EndpointDataSource>()
            .Endpoints
            .OfType<RouteEndpoint>()
            .Where(IsOfAnApi)
            .Where(endpoint => !NamesItsPolicy(endpoint))
            .Select(endpoint => $"{endpoint.DisplayName}: add [Authorize(Policies.Api)]")
            .ToList();

        // Assert
        forgotten.Should().BeEmpty(Listings.Of(forgotten));
    }

    // Routes under test/ are the tests' own, some without a policy on purpose; the other takes only unknown addresses
    private static bool IsOfAnApi(RouteEndpoint endpoint)
    {
        var route = new PathString($"/{endpoint.RoutePattern.RawText?.TrimStart('/')}");
        return ApiPaths.Any(path => route.StartsWithSegments(path))
            && !route.StartsWithSegments("/api/test")
            && !route.StartsWithSegments("/v2/test")
            && endpoint.RoutePattern.RawText != "/api/{**path}";
    }

    private static bool NamesItsPolicy(RouteEndpoint endpoint) =>
        endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null
        || endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Any(data => data.Policy == Policies.Api);
}
