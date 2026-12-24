using System.ComponentModel.DataAnnotations;
using Crawlstone.Engine.Features.Searching;

namespace Crawlstone.Engine.Tests.Features.Searching;

public class SearchOptionsTests : UnitTestBase
{
    [Fact]
    public void Given_Names_Of_Any_Casing_They_Read_As_The_Providers_Are_Written()
    {
        // Act
        var options = new SearchOptions { Order = ["serper", "SearXng", "BRAVE"] };

        // Assert
        options.Order.Should().Equal("Serper", "SearXNG", "Brave");
        options.FindOrder()
            .Should().Equal(SearchProviderKind.Serper, SearchProviderKind.SearXng, SearchProviderKind.Brave);
    }

    [Fact]
    public void Given_An_Unknown_Name_It_Stays_And_The_Message_Names_SearXNG()
    {
        // Arrange
        var options = new SearchOptions { Order = ["Bing"] };

        // Act
        var problems = options.Validate(new ValidationContext(options)).ToList();

        // Assert
        options.Order.Should().Equal("Bing");
        problems.Should().ContainSingle();
        problems[0].ErrorMessage.Should().Be("Enter SearXNG, Brave or Serper, each at most once.");
    }
}
