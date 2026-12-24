using System.Text.Json;
using Crawlstone.Engine.Features.Fetching.Browsing;

namespace Crawlstone.Engine.Tests.Features.Fetching.Browsing;

// What the page is trusted to send, and does not
public class ScriptOutcomeTests : UnitTestBase
{
    [Theory]
    [InlineData("7", "returned something Crawlstone cannot pass on")]
    [InlineData("\"date:7\"", "returned something Crawlstone cannot pass on")]
    [InlineData("\"string:\\\"\\ud83d\\\"\"", "returned text that is not valid Unicode")]
    [InlineData("\"string:\\\"\\\\uD83D\\\"\"", "returned text that is not valid Unicode")]
    [InlineData("\"object:{\\\"\\\\uDC00\\\":1}\"", "returned text that is not valid Unicode")]
    public void Given_An_Outcome_Crawlstone_Cannot_Read_The_Action_Fails(string outcome, string why)
    {
        // Arrange
        using var document = JsonDocument.Parse(outcome);

        // Act
        var read = () => ScriptOutcome.Read(document.RootElement);

        // Assert
        read.Should().Throw<ActionFailedException>().WithMessage(why);
    }
}
