using Crawlstone.Engine.Tests.Infrastructure.Security.Routes.Support;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Routes;

public class AppRouteTests : UnitTestBase
{
    [Theory]
    [InlineData("/api/v1/jobs", "/api/v1/jobs")]
    [InlineData("/api/v1/jobs/{id:guid}/pages", "/api/v1/jobs/0198c3a5-7b1e-7000-8000-000000000001/pages")]
    [InlineData("/jobs/{id}/{page:int?}", "/jobs/0198c3a5-7b1e-7000-8000-000000000001/1")]
    [InlineData("/{**path:file}", "/missing.txt")]
    public void Given_Parameters_The_Path_Has_What_They_Take(string pattern, string path)
    {
        // Act
        var route = new AppRoute(pattern, "GET", null!);

        // Assert
        route.Path.Should().Be(path);
    }

    [Fact]
    public void Given_A_Constraint_It_Does_Not_Know_It_Says_So()
    {
        // Arrange
        var create = () => new AppRoute("/jobs/{day:datetime}", "GET", null!);

        // Act & Assert
        create.Should().Throw<NotSupportedException>();
    }
}
