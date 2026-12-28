using System.Text.Json;
using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Conventions;

// The image has to bring them along. scripts/generate_licenses.py writes the file
public class LicenseTextTests : UnitTestBase
{
    [Fact]
    public void Every_Package_Of_The_App_Has_Its_License_Text()
    {
        // Arrange
        var licenses = File.ReadAllLines(Path.Combine(Repository.Directory, "deploy/third-party-licenses.txt"));

        // Act
        var missing = Packages()
            .Where(package => !licenses.Contains($"- {package}"))
            .ToList();

        // Assert
        Packages().Should().NotBeEmpty();
        missing.Should().BeEmpty(Listings.Of(missing));
    }

    private static List<string> Packages()
    {
        var file = Path.Combine(AppContext.BaseDirectory, "Crawlstone.deps.json");
        using var dependencies = JsonDocument.Parse(File.ReadAllText(file));

        return
        [
            .. dependencies.RootElement
                .GetProperty("libraries")
                .EnumerateObject()
                .Where(library => library.Value.GetProperty("type").GetString() == "package")
                .Select(library => library.Name.Split('/')[0])
        ];
    }
}
