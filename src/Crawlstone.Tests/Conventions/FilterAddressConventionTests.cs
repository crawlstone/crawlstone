using Crawlstone.Tests.Conventions.Support;
using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Conventions;

public class FilterAddressConventionTests : UnitTestBase
{
    [Fact]
    public void No_Page_Changes_The_Address_Itself()
    {
        // Act
        var violations = FilterAddresses.WrittenElsewhere().ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
        FilterAddresses.IsExemptionUsed.Should().BeTrue();
    }

    [Theory]
    [InlineData("Navigation.GetUriWithQueryParameter(name, value)", 1)]
    [InlineData("Navigation.NavigateTo(LinkOf(first), replace: true);", 1)]
    [InlineData("var bare =\n    Navigation.GetUriWithQueryParameters(filters);", 2)]
    public void Given_An_Address_Changed_By_Hand_It_Is_Found(string code, int line)
    {
        // Act
        var lines = FilterAddresses.LinesIn(code);

        // Assert
        lines.Should().Equal(line);
    }
}
