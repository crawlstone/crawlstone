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
    [InlineData("https://a.example/talk?session_id=1234", "https://a.example/talk?session_id=1234")]
    [InlineData("https://a.example/talk?sessionid=keynote", "https://a.example/talk?sessionid=keynote")]
    [InlineData("https://a.example/list?session_id=0123456789abcdef01", "https://a.example/list")]
    [InlineData("https://a.example/list?sessionid=8a1fc3d2-01ab-4c5d-9e8f-001122334455", "https://a.example/list")]
    [InlineData("https://a.example/list?session_id=Ab3-xK9_pQ7-vN2_tR5-wZ1", "https://a.example/list")]
    [InlineData("https://a.example/talk?sid=my-talk-on-dotnet-in-2026",
        "https://a.example/talk?sid=my-talk-on-dotnet-in-2026")]
    [InlineData("https://a.example/a?b=1#/route", "https://a.example/a?b=1#/route")]
    public void Takes_Out_What_Changes_With_Every_Visit(string url, string expected)
    {
        // Act
        var cleaned = SessionIds.Without(new Uri(url));

        // Assert
        cleaned.AbsoluteUri.Should().Be(expected);
    }
}
