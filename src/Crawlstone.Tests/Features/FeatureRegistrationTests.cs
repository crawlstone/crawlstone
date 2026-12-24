using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Features;

public class FeatureRegistrationTests : UnitTestBase
{
    [Fact]
    public void Every_Feature_Folder_Is_Registered_By_The_Engine_Or_The_Dashboard()
    {
        // Arrange
        var engine = Path.Combine(TestSources.RepositoryDirectory, "src", "Crawlstone.Engine");
        var host = Path.Combine(TestSources.RepositoryDirectory, "src", "Crawlstone");
        var registrations = File.ReadAllText(Path.Combine(engine, "Features", "FeatureRegistration.cs"))
            + File.ReadAllText(Path.Combine(host, "DashboardRegistration.cs"));

        // Act
        var missing = new[] { engine, host }
            .SelectMany(project => Directory.EnumerateDirectories(Path.Combine(project, "Features")))
            .Select(folder => Path.GetFileName(folder))
            .Distinct()
            .Where(feature => !registrations.Contains($".Add{feature}()"))
            .ToList();

        // Assert
        missing.Should().BeEmpty();
    }
}
