using System.Text.Json.Nodes;
using Flint.Features.Fetching;
using Flint.Features.Scraping.Requests;
using Flint.Tests.Features.Scraping.Support;

namespace Flint.Tests.Features.Scraping.Requests;

public class LoggedOptionsTests : UnitTestBase
{
    private string Secret => Data.Of<ScrapingTestData>().Secret;

    [Fact]
    public void Given_Headers_Typed_Text_Or_A_Script_Their_Content_Is_Left_Out()
    {
        // Arrange
        var headers = new Dictionary<string, string>
        {
            ["Authorization"] = Secret
        };

        var request = ScrapeRequests.Plain with
        {
            Request = new RequestOptions
            {
                Headers = headers
            },
            Browser = new BrowserOptions
            {
                Actions = [new TypeAction { Text = Secret }, new ScriptAction { Source = Secret }]
            }
        };

        // Act
        var options = LoggedOptions.Of(request);

        // Assert
        options.Should().NotContain(Secret);
        options.Should().Contain("Authorization");
        options.Should().Contain("\"script\"");
    }

    [Fact]
    public void Given_Whole_Lines_In_The_Place_Of_Names_The_Name_They_Begin_With_Is_Kept_Once()
    {
        // Arrange
        var headers = new Dictionary<string, string>
        {
            [$"Authorization: Bearer {Secret}"] = "",
            [$"Authorization: Basic {Secret}"] = "",
            ["X-Caller"] = ""
        };

        var request = ScrapeRequests.Plain with
        {
            Request = new RequestOptions
            {
                Headers = headers
            }
        };

        // Act
        var options = JsonNode.Parse(LoggedOptions.Of(request))!;
        var kept = options["request"]!["headers"]!.AsObject();

        // Assert
        kept.Select(header => header.Key).Should().Equal("Authorization", "X-Caller");
    }

    [Theory]
    [InlineData("Enter", true)]
    [InlineData("ArrowDown", true)]
    [InlineData("Control+A", true)]
    [InlineData("Control+Shift+F5", true)]
    [InlineData("4", false)]
    [InlineData("Shift+G", false)]
    [InlineData("Geheim-123", false)]
    [InlineData("Enter Geheim", false)]
    public void Given_A_Pressed_Key_Only_The_Name_Of_One_Is_Kept(string key, bool isKept)
    {
        // Arrange
        var request = ScrapeRequests.Plain with
        {
            Browser = new BrowserOptions
            {
                Actions = [new PressAction { Key = key }]
            }
        };

        // Act
        var options = JsonNode.Parse(LoggedOptions.Of(request))!;

        // Assert
        options["browser"]!["actions"]![0]!["key"]!.GetValue<string>().Should().Be(isKept ? key : "redacted");
    }

    [Fact]
    public void Holds_The_Options_Without_The_Url()
    {
        // Act
        var options = LoggedOptions.Of(ScrapeRequests.Plain);

        // Assert
        options.Should().Contain("\"markdown\"");
        options.Should().NotContain("shop.example");
    }
}
