using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Features;

public class FeatureRegistrationTests : UnitTestBase
{
    [Fact]
    public void Every_Feature_Folder_Is_Registered_In_AddFeatures()
    {
        // Arrange
        var features = Path.Combine(TestSources.RepositoryDirectory, "src", "Crawlstone", "Features");
        var registrations = File.ReadAllText(Path.Combine(features, "FeatureRegistration.cs"));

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
