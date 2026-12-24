using AngleSharp.Dom;
using Crawlstone.Engine.Features.Content.Dom;
using Crawlstone.Engine.Features.Content.MainContent;

namespace Crawlstone.Engine.Tests.Features.Content.MainContent;

public class ProseTests : UnitTestBase
{
    [Theory]
    [InlineData("<p>{70}</p>", 70)]
    [InlineData("<p>{30}<b>{10}</b><i>{30}</i></p>", 70)]
    [InlineData("<p>{30}</p><p>{40}</p>", 0)]
    [InlineData("<p>{70}<a href=/a>{70}</a></p>", 70)]
    [InlineData("<p>{70}</p><nav><p>{70}</p></nav>", 70)]
    [InlineData("<div><p>{70}</p><ul><li>{80}</li></ul></div>", 150)]
    [InlineData("{70}", 70)]
    [InlineData("<p>{40} 😀</p>", 0)]
    [InlineData("<p>井戸のポンプは三十メートルの深さから水を上げます</p>", 24)]
    public void Given_Blocks_Only_Their_Sentences_Count(string html, int expected)
    {
        // Arrange
        var filled = html
            .Replace("{10}", new string('w', 10))
            .Replace("{30}", new string('w', 30))
            .Replace("{40}", new string('w', 40))
            .Replace("{70}", new string('w', 70))
            .Replace("{80}", new string('w', 80));
        var body = HtmlDom.Parse("<body>" + filled, Ct).Body!;

        // Act
        var prose = new Prose(body, body.Elements(Ct), element => element.LocalName == "nav");

        // Assert
        prose[body].Should().Be(expected);
    }
}
