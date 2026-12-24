using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Features;

public class FeatureRegistrationTests : UnitTestBase
{
    [Fact]
    public void Every_Feature_Folder_Is_Registered_By_The_Engine_Or_The_Dashboard()
    {
        // Arrange
        var project = Path.Combine(TestSources.RepositoryDirectory, "src", "Crawlstone");
        var features = Path.Combine(project, "Features");
        var registrations = File.ReadAllText(Path.Combine(features, "FeatureRegistration.cs"))
            + File.ReadAllText(Path.Combine(project, "DashboardRegistration.cs"));

        // Act
        var missing = Directory
            .EnumerateDirectories(features)
            .Select(folder => Path.GetFileName(folder))
            .Where(feature => !registrations.Contains($".Add{feature}()"))
            .ToList();

        // Assert
        missing.Should().BeEmpty();
    }
}
