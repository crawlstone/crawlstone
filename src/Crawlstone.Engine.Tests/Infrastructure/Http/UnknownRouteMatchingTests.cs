using Crawlstone.Engine.Infrastructure.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;

namespace Crawlstone.Engine.Tests.Infrastructure.Http;

public class UnknownRouteMatchingTests
{
    // As a crawl's routes would stand beside one that names the same path by its id
    private static readonly RouteEndpoint[] Routes =
        [Route("/v2/crawl/active", "GET"), Route("/v2/crawl/{id}", "DELETE")];

    [Theory]
    [InlineData("/v2/crawl/active", "GET")]
    [InlineData("/v2/crawl/active", "DELETE")]
    public void Given_A_Matching_Route_That_Takes_The_Method_It_Is_Not_Another_Method(string path, string method)
    {
        // Act
        var isOtherMethod = UnknownRoutes.IsOtherMethod(Routes, "v2", path, method);

        // Assert
        isOtherMethod.Should().BeFalse();
    }

    [Theory]
    [InlineData("/v2/crawl/active", "POST")]
    [InlineData("/v2/crawl/1", "GET")]
    public void Given_No_Matching_Route_That_Takes_The_Method_It_Is_Another_Method(string path, string method)
    {
        // Act
        var isOtherMethod = UnknownRoutes.IsOtherMethod(Routes, "v2", path, method);

        // Assert
        isOtherMethod.Should().BeTrue();
    }

    [Fact]
    public void Given_Several_Routes_Of_A_Path_Each_Method_Is_Named_Once_In_Order()
    {
        // Arrange
        RouteEndpoint[] routes =
            [Route("/v2/crawl/{id}", "GET"), Route("/v2/crawl/active", "GET"), Route("/v2/crawl/{id}", "DELETE")];

        // Act
        var methods = UnknownRoutes.MethodsOf(routes, "v2", "/v2/crawl/active");

        // Assert
        methods.Should().Equal("DELETE", "GET");
    }

    private static RouteEndpoint Route(string pattern, string method) =>
        new(
            requestDelegate: _ => Task.CompletedTask,
            routePattern: RoutePatternFactory.Parse(pattern),
            order: 0,
            metadata: new EndpointMetadataCollection(new HttpMethodMetadata([method])),
            displayName: pattern);
}
