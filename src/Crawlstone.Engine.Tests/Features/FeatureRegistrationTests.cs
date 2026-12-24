namespace Crawlstone.Engine.Tests.Features;

public class FeatureRegistrationTests : UnitTestBase
{
    [Fact]
    public void Every_Feature_Folder_Of_The_Engine_Is_Registered_By_It()
    {
        // Arrange
        var project = Path.Combine(Repository.Directory, "src", "Crawlstone.Engine");
        var registrations = File.ReadAllText(Path.Combine(project, "Features", "FeatureRegistration.cs"));

        // Act
        var missing = Directory.EnumerateDirectories(Path.Combine(project, "Features"))
            .Select(folder => Path.GetFileName(folder))
            .Where(feature => !registrations.Contains($".Add{feature}()"))
            .ToList();

        // Assert
        missing.Should().BeEmpty();
    }
}
