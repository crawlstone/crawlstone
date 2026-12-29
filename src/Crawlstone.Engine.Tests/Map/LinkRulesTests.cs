using Crawlstone.Engine.Map;

namespace Crawlstone.Engine.Tests.Map;

public class LinkRulesTests : UnitTestBase
{
    [Theory]
    [InlineData("https://a.example/", true)]
    [InlineData("https://a.example/price.pdf", true)]
    [InlineData("https://a.example/v1.2/notes", true)]
    [InlineData("https://a.example/logo.PNG?v=2", false)]
    [InlineData("https://a.example/app.js", false)]
    [InlineData("https://user:word@a.example/", false)]
    [InlineData("ftp://a.example/", false)]
    [InlineData("mailto:anna@a.example", false)]
    [InlineData("https://a.example/a/b/a/b/a/b/a/b", true)]
    [InlineData("https://a.example/a/b/a/b/a/b/a/b/a", false)]
    [InlineData("https://a.example//////", false)]
    [InlineData("https://\u0378.example/", false)]
    public void Tells_A_Page_From_Files_And_Loops(string url, bool expected)
    {
        // Act
        var isPage = LinkRules.IsPage(new Uri(url));

        // Assert
        isPage.Should().Be(expected);
    }

    [Theory]
    [InlineData(2_048, true)]
    [InlineData(2_049, false)]
    public void Leaves_Out_A_Url_Past_The_Limit(int length, bool expected)
    {
        // Arrange
        var url = "https://a.example/".PadRight(length, 'x');

        // Act
        var isPage = LinkRules.IsPage(new Uri(url));

        // Assert
        isPage.Should().Be(expected);
    }
}
