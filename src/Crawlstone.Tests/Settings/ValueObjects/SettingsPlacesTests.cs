using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Settings.ValueObjects;
using Crawlstone.Tests.Security.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Settings.ValueObjects;

[Collection(nameof(ProductionTestCollection))]
public class SettingsPlacesTests(ProductionFixture fixture) : TestBase(fixture)
{
    private IReadOnlyList<EditableSection> Sections => [.. Host.Services.GetServices<EditableSection>()];

    [Fact]
    public void Every_Editable_Section_Has_A_Place_And_Every_Place_A_Section()
    {
        // Act
        var placed = SettingsPlaces.All.SelectMany(place => place.Sections);

        // Assert
        placed.Should().BeEquivalentTo(Sections.Select(section => section.Key).Distinct());
    }

    [Fact]
    public void Every_Place_Has_An_Address_Of_Its_Own()
    {
        // Act
        var addresses = SettingsPlaces.All.Select(place => place.Href);

        // Assert
        addresses.Should().OnlyHaveUniqueItems();
        addresses.Should().Contain("/settings/language-model");
    }

    [Fact]
    public void Given_A_Section_Without_A_Place_It_Is_Shown_At_The_End()
    {
        // Arrange
        var unknown = new EditableSection("Sample", "Sample", []);

        // Act
        var places = SettingsPlaces.Of([unknown, .. Sections]);

        // Assert
        places[^1].Href.Should().Be("/settings/sample");
        places.Should().HaveCount(SettingsPlaces.All.Count + 1);
    }
}
