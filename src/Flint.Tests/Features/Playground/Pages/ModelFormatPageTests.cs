using System.Text.Json;
using Flint.Features.Scraping;
using Flint.Infrastructure.Errors;
using Flint.Tests.Features.Playground.Support;

namespace Flint.Tests.Features.Playground.Pages;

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
        cut.Find(".options .form-field-error").TextContent.Trim().Should().Be(problem);
        Scraper.Asked.Should().BeEmpty();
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
        cut.Find(".options-note").TextContent.Should().Contain("none is set up");
        cut.Find(".options-note a").GetAttribute("href").Should().Be("/settings/llm");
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
        cut.FindAll(".options-note").Should().BeEmpty();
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
        await cut.Button("Summary").ClickAsync();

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
            new FlintException(new FlintError(ErrorCode.LlmUnavailable, Playground.Text)), "&formats=summary");

        // Assert
        cut.Find(".problem a").GetAttribute("href").Should().Be("/settings/llm");
    }
}
