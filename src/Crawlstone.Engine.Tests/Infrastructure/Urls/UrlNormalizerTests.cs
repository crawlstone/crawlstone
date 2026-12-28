using Crawlstone.Engine.Infrastructure.Urls;
using Crawlstone.Engine.Tests.Infrastructure.Urls.Support;

namespace Crawlstone.Engine.Tests.Infrastructure.Urls;

public class UrlNormalizerTests : UnitTestBase
{
    // What random URLs are put together from: everything that has a rule, and what could break one
    private static readonly string[] Pieces =
    [
        "a", "Z", "9", "/", "/", ".", "..", "%", "%2", "%2e", "%2F", "%25", "%c3%a9", "%E9", "é", " ", "?", "&", "=",
        "#", "#!", "#/", "utm_x", "gclid", "+", ";", ":", "@", "[", "]", "{", "|", "\\", "\"", "<", "^", "`", "'"
    ];

    [Theory]
    [InlineData("HTTP://Example.ORG/Path", "http://example.org/Path")]
    [InlineData("https://example.org", "https://example.org/")]
    [InlineData("http://example.org:80/", "http://example.org/")]
    [InlineData("https://example.org:443/a", "https://example.org/a")]
    [InlineData("http://example.org:443/a", "http://example.org:443/a")]
    [InlineData("http://example.org:8080/a", "http://example.org:8080/a")]
    [InlineData("https://bücher.example/a", "https://xn--bcher-kva.example/a")]
    [InlineData("https://BÜCHER.example/", "https://xn--bcher-kva.example/")]
    [InlineData("https://xn--bcher-kva.example/", "https://xn--bcher-kva.example/")]
    [InlineData("http://[2001:DB8:0:0:0:0:0:1]:8080/x", "http://[2001:db8::1]:8080/x")]
    [InlineData("http://2130706433/", "http://127.0.0.1/")]
    [InlineData("https://example.org/a/./b/../c", "https://example.org/a/c")]
    [InlineData("https://example.org/a/%2E%2E/c", "https://example.org/c")]
    [InlineData("https://example.org/a/b/..", "https://example.org/a/")]
    [InlineData("https://example.org/../../a", "https://example.org/a")]
    [InlineData("https://example.org//a//b/", "https://example.org//a//b/")]
    [InlineData("https://example.org/%7Euser/%41", "https://example.org/~user/A")]
    [InlineData("https://example.org/a%2fb?c=%26%3d", "https://example.org/a%2Fb?c=%26%3D")]
    [InlineData("https://example.org/a b?q=c d", "https://example.org/a%20b?q=c%20d")]
    [InlineData("https://example.org/é?ü=%c3%bc", "https://example.org/%C3%A9?%C3%BC=%C3%BC")]
    [InlineData("https://example.org/%e9", "https://example.org/%E9")]
    [InlineData("https://example.org/100%", "https://example.org/100%25")]
    [InlineData("https://example.org/?b=2&a=1&b=1", "https://example.org/?b=2&a=1&b=1")]
    [InlineData("https://example.org/?utm_source=x&a=1&UTM_Medium=y&b", "https://example.org/?a=1&b")]
    [InlineData("https://example.org/?gclid=1&fbclid=2&msclkid=3&mc_eid=4", "https://example.org/")]
    [InlineData("https://example.org/?gclid2=1&autm_x=2", "https://example.org/?gclid2=1&autm_x=2")]
    [InlineData("https://example.org/?&a=1&&", "https://example.org/?a=1")]
    [InlineData("https://example.org/?", "https://example.org/")]
    [InlineData("https://example.org/a#section", "https://example.org/a")]
    [InlineData("https://example.org/#!/a/b", "https://example.org/#!/a/b")]
    [InlineData("https://example.org/#/route?x=1", "https://example.org/#/route?x=1")]
    [InlineData("https://user:pw@example.org/a", "https://user:pw@example.org/a")]
    public void Given_A_Url_It_Has_One_Normal_Form(string url, string normalized)
    {
        // Act
        var first = UrlNormalizer.Normalize(new Uri(url));
        var second = UrlNormalizer.Normalize(new Uri(first));

        // Assert
        first.Should().Be(normalized);
        second.Should().Be(normalized);
    }

    [Fact]
    public void Given_Random_Urls_Normalizing_Twice_Changes_Nothing()
    {
        // Arrange
        var urls = Enumerable
            .Range(0, 5000)
            .Select(_ => RandomUrl())
            .ToList();

        // Act
        var changed = urls
            .Select(url => UrlNormalizer.Normalize(url))
            .Where(normalized => UrlNormalizer.Normalize(new Uri(normalized)) != normalized)
            .ToList();

        // Assert
        changed.Should().BeEmpty();
    }

    [Theory]
    [InlineData("http://example.org/a")]
    [InlineData("https://example.org/a")]
    [InlineData("https://www.example.org/a/")]
    [InlineData("http://WWW.example.org:80/a?utm_id=1#top")]
    public void Given_Spellings_Of_One_Page_They_Share_A_Key(string url)
    {
        // Act
        var key = UrlNormalizer.SamePageKey(new Uri(url));

        // Assert
        key.Should().Be("example.org/a");
    }

    [Theory]
    [InlineData("https://sub.example.org/a")]
    [InlineData("https://example.org/A")]
    [InlineData("https://example.org:8443/a")]
    [InlineData("https://example.org/a?x=1")]
    [InlineData("https://example.org/a#/b")]
    [InlineData("https://alice@example.org/a")]
    [InlineData("https://example.org/a//")]
    public void Given_Another_Page_The_Key_Differs(string url)
    {
        // Act
        var key = UrlNormalizer.SamePageKey(new Uri(url));

        // Assert
        key.Should().NotBe("example.org/a");
    }

    [Theory]
    [InlineData("ftp://example.org/")]
    [InlineData("file:///etc/passwd")]
    [InlineData("mailto:someone@example.org")]
    public void Given_A_Scheme_Other_Than_The_Web_It_Is_Refused(string url)
    {
        // Act
        var normalize = () => UrlNormalizer.Normalize(new Uri(url));

        // Assert
        normalize.Should().Throw<ArgumentException>();
    }

    private Uri RandomUrl()
    {
        var parts = Data.Of<UrlTestData>();
        var tail = string.Concat(parts.Pick(Pieces));

        return new Uri($"https://example.org/{tail}");
    }
}
