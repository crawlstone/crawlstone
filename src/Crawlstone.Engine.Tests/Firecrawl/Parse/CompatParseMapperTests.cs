using System.Text.Json;
using Crawlstone.Engine.Firecrawl.Parse;
using Crawlstone.Engine.Firecrawl.Scrape;
using Crawlstone.Engine.Scrape.Formats;

namespace Crawlstone.Engine.Tests.Firecrawl.Parse;

public class CompatParseMapperTests : UnitTestBase
{
    [Fact]
    public void Given_The_Old_Format_Query_It_Becomes_What_It_Is_In_A_Scrape()
    {
        // Act
        var formats = FormatsOf(
            """
            {
              "formats": [
                { "type": "query", "prompt": "How much?" }, { "type": "query", "prompt": "Who?", "mode": "directQuote" }
              ]
            }
            """);

        // Assert
        formats.Should().Equal(new QuestionFormat { Question = "How much?" }, new HighlightsFormat { Query = "Who?" });
    }

    [Theory]
    [InlineData("return-partial", true)]
    [InlineData("fail", false)]
    public void Given_A_Partial_Answer_Is_Enough_The_Markdown_Comes_With_What_A_Model_Writes(
        string behavior, bool hasMarkdown)
    {
        // Act
        var formats = FormatsOf($$"""{ "formats": ["summary"], "timeoutBehavior": "{{behavior}}" }""");

        // Assert
        formats.OfType<MarkdownFormat>().Any().Should().Be(hasMarkdown);
    }

    private static IReadOnlyList<FormatRequest> FormatsOf(string sent)
    {
        var options = JsonSerializer.Deserialize<CompatScrapeOptions>(sent, JsonSerializerOptions.Web)!;

        return CompatParseMapper.Map(options).Options.Formats;
    }
}
