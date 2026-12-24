using Crawlstone.Engine.Features.Fetching.Browsing;

namespace Crawlstone.Engine.Tests.Features.Fetching.Browsing;

public class NamedSiteTests : UnitTestBase
{
    [Theory]
    [InlineData("https://shop.example/login", "https://shop.example/account?step=2")]
    [InlineData("https://shop.example/", "https://www.shop.example/")]
    [InlineData("https://www.shop.example/", "https://shop.example/")]
    [InlineData("https://shop.example/", "https://SHOP.example.:443/")]
    [InlineData("http://shop.example/", "https://shop.example/")]
    [InlineData("http://shop.example/", "https://www.shop.example/")]
    [InlineData("http://shop.example:8080/", "http://shop.example:8080/a")]
    [InlineData("https://bücher.example/", "https://xn--bcher-kva.example/")]
    public void Given_An_Address_Of_The_Same_Host_It_Belongs_To_The_Site(string named, string reached)
    {
        // Act
        var covers = new NamedSite(new Uri(named)).Covers(reached);

        // Assert
        covers.Should().BeTrue();
    }

    [Theory]
    [InlineData("https://shop.example/", "https://other.example/")]
    [InlineData("https://shop.example/", "http://shop.example/")]
    [InlineData("https://shop.example/", "http://www.shop.example/")]
    [InlineData("https://shop.example/", "https://login.shop.example/")]
    [InlineData("https://login.shop.example/", "https://shop.example/")]
    [InlineData("https://shop.example/", "https://shop.example:8443/")]
    [InlineData("http://shop.example:8080/", "https://shop.example/")]
    [InlineData("http://shop.example:8080/", "https://shop.example:8080/")]
    [InlineData("https://shop.example/", "https://shop.example.other.example/")]
    [InlineData("https://shop.example/", "https://wwwshop.example/")]
    [InlineData("https://shop.example/", "https://shop.example@other.example/")]
    [InlineData("https://shop.example/", "about:blank")]
    [InlineData("https://shop.example/", "chrome-error://chromewebdata/")]
    [InlineData("https://shop.example/", "blob:https://shop.example/1b0e")]
    [InlineData("https://shop.example/", "")]
    public void Given_Any_Other_Address_It_Does_Not(string named, string reached)
    {
        // Act
        var covers = new NamedSite(new Uri(named)).Covers(reached);

        // Assert
        covers.Should().BeFalse();
    }
}
