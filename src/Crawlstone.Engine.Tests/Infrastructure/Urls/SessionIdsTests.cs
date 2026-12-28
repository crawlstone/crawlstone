using Crawlstone.Engine.Infrastructure.Urls;

namespace Crawlstone.Engine.Tests.Infrastructure.Urls;

public class SessionIdsTests : UnitTestBase
{
    [Theory]
    [InlineData("https://a.example/list;jsessionid=8A1F?page=2", "https://a.example/list?page=2")]
    [InlineData("https://a.example/list?PHPSESSID=8a1f&page=2", "https://a.example/list?page=2")]
    [InlineData("https://a.example/list?page=2&sid=0123456789abcdef01", "https://a.example/list?page=2")]
    [InlineData("https://a.example/list?ASPSESSIONIDQQ=x", "https://a.example/list")]
    [InlineData("https://a.example/story?sid=1234", "https://a.example/story?sid=1234")]
    [InlineData("https://a.example/a?b=1#/route", "https://a.example/a?b=1#/route")]
    public void Takes_Out_What_Changes_With_Every_Visit(string url, string expected)
    {
        // Act
        var cleaned = SessionIds.Without(new Uri(url));

        // Assert
        cleaned.AbsoluteUri.Should().Be(expected);
    }
}
