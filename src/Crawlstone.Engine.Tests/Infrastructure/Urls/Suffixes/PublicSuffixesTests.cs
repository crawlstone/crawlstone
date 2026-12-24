using Crawlstone.Engine.Infrastructure.Urls.Suffixes;

namespace Crawlstone.Engine.Tests.Infrastructure.Urls.Suffixes;

public class PublicSuffixesTests : UnitTestBase
{
    [Theory]
    [InlineData("https://www.example.co.uk/a", "example.co.uk")]
    [InlineData("https://a.b.example.com:8443/", "example.com")]
    [InlineData("https://anna.github.io/", "anna.github.io")]
    [InlineData("https://shop.wien.gv.at/", "wien.gv.at")]
    [InlineData("https://a.b.c.ck/", "b.c.ck")]
    [InlineData("https://a.www.ck/", "www.ck")]
    [InlineData("https://shop.fahrräder.at./", "xn--fahrrder-4za.at")]
    [InlineData("https://sub.docs.test/", "docs.test")]
    [InlineData("https://co.uk/", null)]
    [InlineData("https://github.io/", null)]
    [InlineData("https://localhost/", null)]
    [InlineData("https://192.0.2.10/", null)]
    [InlineData("https://[2001:db8::1]/", null)]
    public void Finds_The_Domain_Somebody_Registered(string url, string? expected)
    {
        // Act
        var domain = PublicSuffixes.RegistrableDomainOf(new Uri(url));

        // Assert
        domain.Should().Be(expected);
    }
}
