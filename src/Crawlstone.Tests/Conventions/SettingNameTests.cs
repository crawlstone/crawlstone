using Crawlstone.Tests.Conventions.Support;
using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Conventions;

public class SettingNameTests
{
    [Fact]
    public void Every_Setting_Is_Reached_By_A_Variable_Of_The_Example()
    {
        // Act
        var violations = SettingKeys.All
            .Where(key => !SettingKeys.Documented.Values.Any(documented => SettingKeys.Sets(documented, key)))
            .ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
    }

    [Fact]
    public void Every_Variable_Of_The_Example_Sets_A_Setting()
    {
        // Act
        var violations = SettingKeys.Documented
            .Where(variable => !SettingKeys.All.Any(key => SettingKeys.Sets(variable.Value, key)))
            .Select(variable => variable.Key)
            .ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
    }

    [Fact]
    public void Every_Variable_Of_The_Example_Is_On_The_Configuration_Page()
    {
        // Arrange
        var page = File.ReadAllText(Path.Combine(Repository.Directory, "docs", "configuration.md"));

        // Act
        var violations = SettingKeys.Documented.Keys
            .Where(variable => !page.Contains($"`{variable}`", StringComparison.Ordinal))
            .ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
    }

    [Fact]
    public void Every_Variable_Of_The_Example_Has_Its_Short_Name()
    {
        // Act
        var violations = SettingKeys.Documented.Keys
            .Where(variable => variable.Contains("__", StringComparison.Ordinal))
            .ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
    }

    [Fact]
    public void No_Section_Ends_In_Ing()
    {
        // Act
        var violations = SettingKeys.Sections
            .Where(section => section.EndsWith("ing", StringComparison.OrdinalIgnoreCase))
            .ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
    }
}
