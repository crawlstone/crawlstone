using System.Text.Json;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Infrastructure.Json;

namespace Crawlstone.Engine.Tests.Fetch.Actions;

public class PageActionJsonTests : UnitTestBase
{
    [Theory]
    [InlineData("{\"type\":\"wait\",\"milliseconds\":500}")]
    [InlineData("{\"type\":\"click\",\"selector\":\"a\",\"all\":false}")]
    [InlineData("{\"type\":\"type\",\"text\":\"hi\"}")]
    [InlineData("{\"type\":\"press\",\"key\":\"Enter\"}")]
    [InlineData("{\"type\":\"scroll\",\"direction\":\"down\",\"amount\":\"viewport\",\"maxScrolls\":1}")]
    [InlineData("{\"type\":\"screenshot\",\"fullPage\":true}")]
    [InlineData("{\"type\":\"scrape\"}")]
    [InlineData("{\"type\":\"script\",\"source\":\"go()\"}")]
    [InlineData("{\"type\":\"pdf\",\"landscape\":false,\"scale\":1}")]
    public void Given_An_Action_Reading_And_Writing_It_Keeps_It(string json)
    {
        // Act
        var action = JsonSerializer.Deserialize<PageAction>(json, CrawlstoneJson.Options);
        var written = JsonSerializer.Serialize(action, CrawlstoneJson.Options);

        // Assert
        written.Should().Be(json);
    }

    [Theory]
    [InlineData("\"half\"")]
    [InlineData("1.5")]
    [InlineData("true")]
    public void Given_An_Amount_That_Means_Nothing_It_Is_Refused(string amount)
    {
        // Act
        var read = () => JsonSerializer.Deserialize<ScrollAmount>(amount, CrawlstoneJson.Options);

        // Assert
        read.Should().Throw<JsonException>();
    }
}
