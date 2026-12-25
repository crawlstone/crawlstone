using Crawlstone.Engine.Features.Searching;
using Microsoft.Extensions.Configuration;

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
    public void Given_A_Configured_Order_It_Replaces_The_Default()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([KeyValuePair.Create<string, string?>("Order:0", "Brave")])
            .Build();

        // Act
        var options = configuration.Get<SearchOptions>()!;

        // Assert
        options.FindOrder().Should().Equal(SearchProviderKind.Brave);
        new SearchOptions().FindOrder()
            .Should().Equal(SearchProviderKind.SearXng, SearchProviderKind.Brave, SearchProviderKind.Serper);
    }

    [Fact]
    public void Given_An_Unknown_Name_It_Stays_And_The_Message_Names_SearXNG()
    {
        // Arrange
        var options = new SearchOptions { Order = ["Bing"] };

        // Act
        var problems = new SearchOptionsValidator().Validate(options).Errors;

        // Assert
        options.Order.Should().Equal("Bing");
        problems.Should().ContainSingle();
        problems[0].ErrorMessage.Should().Be("Crawlstone:Search:Order takes SearXng, Brave and Serper, each at most once.");
    }
}
