using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Authorization;

[Collection(nameof(AppTestCollection))]
public class EndpointPolicyTests(AppFixture fixture) : TestBase(fixture)
{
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

    private static bool IsOfAnApi(RouteEndpoint endpoint)
    {
        var route = $"/{endpoint.RoutePattern.RawText?.TrimStart('/')}";
        return route.StartsWith("/api/v1/") || (route.StartsWith("/v2/") && !route.StartsWith("/v2/test/"));
    }

    private static bool NamesItsPolicy(RouteEndpoint endpoint) =>
        endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null
        || endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Any(data => data.Policy == Policies.Api);
}
