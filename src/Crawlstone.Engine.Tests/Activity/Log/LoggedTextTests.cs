using Crawlstone.Engine.Activity.Log;

namespace Crawlstone.Engine.Tests.Activity.Log;

public class LoggedTextTests : UnitTestBase
{
    // As long as the tokens of the blob store
    private const string Token = "q3Zk0b9xTn4-Yw7_LmPcRsUvA1dEfGhIjKlMnOpQrSt";

    [Theory]
    [InlineData("https://example.org/a?b=c", "https://example.org/a?b=c")]
    [InlineData("http://EXAMPLE.org:8080/A", "http://example.org:8080/A")]
    [InlineData("https://münchen.example/", "https://xn--mnchen-3ya.example/")]
    [InlineData("http://[::1]:80/a", "http://[::1]/a")]
    [InlineData("ftp://anna:geheim@example.org/a?token=geheim", "ftp://example.org/")]
    public void Given_A_Url_It_Is_Kept_With_Its_Query(string url, string expected)
    {
        // Act
        var logged = LoggedText.Of(new Uri(url));

        // Assert
        logged.Should().Be(expected);
    }

    [Theory]
    [InlineData("https://anna:geheim@example.org/a")]
    [InlineData("https://example.org/a?token=geheim")]
    [InlineData("https://example.org/a?b=c&api_key=geheim&d=e")]
    [InlineData("https://example.org/a?ACCESS_TOKEN=geheim")]
    [InlineData("https://example.org/a?X-Amz-Signature=geheim")]
    [InlineData("https://example.org/a?password=geheim")]
    [InlineData("https://example.org/a?accessToken=geheim")]
    [InlineData("javascript:geheim")]
    [InlineData("mailto:geheim@example.org")]
    [InlineData("token://geheim")]
    [InlineData("file:///home/geheim")]
    [InlineData("https://\u0378.example/geheim")]
    public void Given_A_Secret_In_A_Url_It_Is_Left_Out(string url)
    {
        // Act
        var logged = LoggedText.Of(new Uri(url));

        // Assert
        (logged ?? "").Should().NotContain("geheim");
    }

    [Theory]
    [InlineData("https://example.org/a?monkey=banana&author=anna&keyboard=qwertz")]
    [InlineData("https://example.org/files/annual-report.pdf")]
    public void Given_What_Only_Looks_Like_A_Secret_It_Stays(string url)
    {
        // Act
        var logged = LoggedText.Of(new Uri(url));

        // Assert
        logged.Should().Be(url);
    }

    [Theory]
    [InlineData($"https://crawlstone.example/files/{Token}", "https://crawlstone.example/files/redacted")]
    [InlineData($"/FILES/{Token}?a=b", "/FILES/redacted?a=b")]
    [InlineData($"See /files/{Token} and /files/{Token}.", "See /files/redacted and /files/redacted")]
    public void Given_The_Link_Of_A_File_Its_Token_Is_Left_Out(string text, string expected)
    {
        // Act
        var logged = LoggedText.Of(text);

        // Assert
        logged.Should().Be(expected);
    }

    [Fact]
    public void Given_A_Null_Character_Or_A_Long_Text_Postgres_Can_Store_It()
    {
        // Act
        var logged = LoggedText.Of("a\0b" + new string('c', 10_000));

        // Assert
        logged.Should().StartWith("abc");
        logged.Length.Should().Be(4_097);
    }
}
