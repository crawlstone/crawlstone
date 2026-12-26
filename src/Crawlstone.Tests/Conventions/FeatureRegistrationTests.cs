using Crawlstone.Tests.Conventions.Support;

namespace Crawlstone.Tests.Conventions;

public class FeatureRegistrationTests : UnitTestBase
{
    [Fact]
    public void Every_Feature_Folder_Of_The_Dashboard_Alone_Is_Registered_By_It()
    {
        // Arrange
        var project = Path.Combine(Repository.Directory, "src", "Crawlstone");
        var engine = Path.Combine(Repository.Directory, "src", "Crawlstone.Engine");
        var registrations = File.ReadAllText(Path.Combine(project, "Program.cs"));

        // Act
        var dashboardOnly = FeatureLayers.Folders
            .Where(feature => !Directory.Exists(Path.Combine(engine, "Features", feature)))
            .ToList();

        var missing = dashboardOnly
            .Where(feature => !registrations.Contains($".Add{feature}()"))
            .ToList();

        // Assert
        dashboardOnly.Should().Contain("Playground");
        missing.Should().BeEmpty();
    }
}
