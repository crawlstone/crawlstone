using System.Text.Json;
using System.Text.Json.Nodes;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Scrape.Formats;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Tests.Scrape.Support;

namespace Crawlstone.Engine.Tests.Scrape.Requests;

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
    [InlineData("at", "at")]
    [InlineData("AT", "AT")]
    [InlineData("Bearer x", "redacted")]
    [InlineData("anna:x@a.test", "redacted")]
    public void Given_A_Country_Or_A_Language_Only_One_A_Request_Can_Have_Is_Kept(string code, string kept)
    {
        // Arrange
        var request = ScrapeRequests.Plain with
        {
            Request = new RequestOptions
            {
                Country = code,
                Languages = ["de-AT", code]
            }
        };

        // Act
        var options = JsonNode.Parse(LoggedOptions.Of(request))!["request"]!;

        // Assert
        options["country"]!.GetValue<string>().Should().Be(kept);
        options["languages"]!.AsArray().Select(language => language!.GetValue<string>()).Should().Equal("de-AT", kept);
    }

    [Theory]
    [InlineData("""{"properties":{"title":{"type":"string"}}}""", true)]
    [InlineData("""{"properties":{"title":{"type":"text"}}}""", false)]
    public void Given_A_Schema_Only_One_A_Request_Can_Have_Is_Kept(string schema, bool isKept)
    {
        // Arrange
        var format = new JsonFormat
        {
            Prompt = "Titel",
            Schema = JsonElement.Parse(schema)
        };

        var request = ScrapeRequests.Plain with
        {
            Formats = [new MarkdownFormat(), format]
        };

        // Act
        var options = JsonNode.Parse(LoggedOptions.Of(request))!;
        var logged = options["formats"]![1]!;

        // Assert
        logged["prompt"]!.GetValue<string>().Should().Be("Titel");
        logged["schema"]!.ToJsonString().Should().Be(isKept ? schema : "\"redacted\"");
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
    public void Given_A_Number_Json_Has_No_Word_For_The_Options_Are_Still_Told()
    {
        // Arrange
        var request = ScrapeRequests.Plain with
        {
            Browser = new BrowserOptions
            {
                Actions = [new PdfAction { Scale = double.PositiveInfinity }]
            }
        };

        // Act
        var options = JsonNode.Parse(LoggedOptions.Of(request))!;

        // Assert
        options["browser"]!["actions"]![0]!["scale"]!.GetValue<string>().Should().Be("Infinity");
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
