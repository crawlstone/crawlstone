using Crawlstone.Engine.Scrape.Requests;

namespace Crawlstone.Engine.Tests.Scrape.Requests;

public class TargetUrlTests : UnitTestBase
{
    [Theory]
    [InlineData("example.org", "https://example.org/")]
    [InlineData("example.org/a?b=c", "https://example.org/a?b=c")]
    [InlineData("//example.org/a", "https://example.org/a")]
    [InlineData("example.org:8080/a", "https://example.org:8080/a")]
    [InlineData("localhost:8080", "https://localhost:8080/")]
    [InlineData("example.org/a?next=http://other.example", "https://example.org/a?next=http://other.example")]
    [InlineData("[::1]/a", "https://[::1]/a")]
    [InlineData("http://example.org/a", "http://example.org/a")]
    public void Given_A_Missing_Scheme_It_Becomes_Https(string written, string expected)
    {
        // Act
        var url = TargetUrl.Complete(new Uri(written, UriKind.RelativeOrAbsolute));

        // Assert
        url.AbsoluteUri.Should().Be(expected);
    }

    [Theory]
    [InlineData("https://example.org/a#top", "https://example.org/a")]
    [InlineData("https://example.org/a?b=c#", "https://example.org/a?b=c")]
    [InlineData("https://example.org/#!/inbox", "https://example.org/#!/inbox")]
    [InlineData("https://example.org/#/inbox", "https://example.org/#/inbox")]
    public void Given_A_Fragment_Only_An_Apps_Route_Stays(string written, string expected)
    {
        // Act
        var url = TargetUrl.Complete(new Uri(written));

        // Assert
        url.AbsoluteUri.Should().Be(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("/etc/passwd")]
    [InlineData("?a=b")]
    [InlineData("not a url")]
    [InlineData("file:///etc/passwd")]
    [InlineData("javascript:alert(1)")]
    [InlineData("user:password@example.org")]
    [InlineData("https://example.org\u200d/")]
    public void Given_No_Web_Address_It_Is_None_Afterwards_Either(string written)
    {
        // Act
        var url = TargetUrl.Complete(new Uri(written, UriKind.RelativeOrAbsolute));

        // Assert
        TargetUrl.IsWeb(url).Should().BeFalse();
    }
}
