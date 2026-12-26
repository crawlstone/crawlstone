namespace Crawlstone.Engine.Tests;

public class FeatureConfigurationTests : UnitTestBase
{
    // What every feature shares, and the build's output
    private static readonly string[] Shared = ["Common", "Critterstack", "Security", "Telemetry", "bin", "obj"];

    [Fact]
    public void Every_Feature_Folder_Of_The_Engine_Is_Registered_By_It()
    {
        // Arrange
        var project = Path.Combine(Repository.Directory, "src", "Crawlstone.Engine");
        var registrations = File.ReadAllText(Path.Combine(project, "EngineConfiguration.cs"));

        // Act
        var missing = Directory.EnumerateDirectories(project)
            .Select(folder => Path.GetFileName(folder))
            .Except(Shared)
            .Where(feature => !registrations.Contains($".Add{feature}()"))
            .ToList();

        // Assert
        missing.Should().BeEmpty();
    }
}
