using System.Text.Json;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Scrape.Formats;
using Crawlstone.Tests.Components.Playground.Support;

namespace Crawlstone.Tests.Components.Playground;

// What a language model writes, asked for and shown
public class ModelFormatPageTests : PlaygroundPageTestBase
{
    [Fact]
    public async Task Given_A_Prompt_And_A_Schema_The_Request_Has_Both()
    {
        // Arrange
        var schema = Uri.EscapeDataString("""{"type":"object"}""");

        // Act
        await StartScrapeAsync($"&formats=json&prompt=Preise&schema={schema}");
        var format = (JsonFormat)Scraper.Asked[0].Request.Formats.Single();

        // Assert
        format.Prompt.Should().Be("Preise");
        format.Schema!.Value.GetRawText().Should().Be("""{"type":"object"}""");
    }

    [Theory]
    [InlineData("", "Say what to read out of the page, here or as a schema.")]
    [InlineData("&schema=%7B%0A%22a%22", "This is not valid JSON. Look at line 2.")]
    [InlineData("&schema=%5B%5D", "A schema is a JSON object, in curly braces.")]
    public async Task Given_Json_Without_A_Usable_Question_It_Says_What_Is_Wrong(string query, string problem)
    {
        // Arrange
        var cut = RenderPage($"?url=shop.example&formats=json{query}");

        // Act
        await cut.Find("form.bar").SubmitAsync();

        // Assert
        cut.Find(".formats .form-field-error").TextContent.Trim().Should().Be(problem);
        Scraper.Asked.Should().BeEmpty();
    }

    [Theory]
    [InlineData("The schema is nested too deep.", "JSON Schema")]
    [InlineData("The prompt of `json` can have up to 10000 characters.", "What to read out")]
    public async Task Given_A_Refusal_Of_The_Api_It_Stands_At_The_Part_Of_The_Format_It_Is_About(
        string message, string field)
    {
        // Arrange
        var error = new CrawlstoneError(ErrorCode.InvalidRequest, message)
        {
            Details = new Dictionary<string, string[]>
            {
                ["formats"] = [message]
            }
        };

        // Act
        var cut = await FailAsync(new CrawlstoneException(error), "&formats=json&prompt=a&schema=%7B%7D");

        // Assert
        await cut.WaitForAssertionAsync(
            () => cut.Labelled(field).GetAttribute("aria-invalid").Should().Be("true"));
        cut.FindAll(".formats .form-field-error").Should().ContainSingle();
    }

    [Theory]
    [InlineData("json")]
    [InlineData("summary")]
    public void Given_No_Model_It_Says_So_Before_The_Run_And_Leads_To_The_Settings(string format)
    {
        // Arrange
        Extractor.IsConfigured = false;

        // Act
        var cut = RenderPage($"?formats=markdown,{format}");

        // Assert
        cut.Find(".formats-note").TextContent.Should().Contain("none is set up");
        cut.Find(".formats-note a").GetAttribute("href").Should().Be("/settings/language-model");
    }

    [Theory]
    [InlineData(true, "?formats=json")]
    [InlineData(false, "?formats=markdown")]
    public void Given_A_Model_Or_No_Need_Of_One_Nothing_Is_Said(bool hasModel, string query)
    {
        // Arrange
        Extractor.IsConfigured = hasModel;

        // Act
        var cut = RenderPage(query);

        // Assert
        cut.FindAll(".formats-note").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Json_And_A_Summary_Each_Has_A_Tab_And_Json_Is_Indented()
    {
        // Arrange
        var result = Playground.Result with
        {
            Markdown = null,
            Json = JsonDocument.Parse("""{"name":"Käse"}""").RootElement,
            Summary = Playground.Text
        };

        // Act
        var cut = await ScrapeAsync(result);
        var json = cut.Find("pre").TextContent;
        await cut.ResultTab("Summary").ClickAsync();

        // Assert
        cut.ResultTabs().Should().Equal("JSON", "Summary");
        json.Should().Be($"{{{Environment.NewLine}  \"name\": \"Käse\"{Environment.NewLine}}}");
        cut.Find(".scraped-summary").TextContent.Should().Be(Playground.Text);
    }

    [Fact]
    public async Task Given_No_Model_For_The_Only_Format_The_Failure_Leads_To_The_Settings()
    {
        // Act
        var cut = await FailAsync(
            new CrawlstoneException(
                new CrawlstoneError(ErrorCode.LlmUnavailable, Playground.Text)), "&formats=summary");

        // Assert
        cut.Find(".problem a").GetAttribute("href").Should().Be("/settings/language-model");
    }
}
