using Crawlstone.Engine.Search.Options;
using Microsoft.Extensions.Configuration;

namespace Crawlstone.Engine.Tests.Search.Options;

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
            .Should().Equal(
                SearchProviderKind.SearXng, SearchProviderKind.Brave, SearchProviderKind.Serper,
                SearchProviderKind.Litescrape);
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
        problems[0].ErrorMessage.Should().Be(
            "Search:Order takes SearXng, Brave, Serper and Litescrape, each at most once.");
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(15, true)]
    [InlineData(16, false)]
    public void Given_A_Number_Of_Paid_Calls_It_Lies_Within_What_A_Search_Can_Use(int calls, bool isValid)
    {
        // Arrange
        var options = new SearchOptions { MaxPaidCalls = calls };

        // Act
        var result = new SearchOptionsValidator().Validate(options);

        // Assert
        result.IsValid.Should().Be(isValid);
    }
}
