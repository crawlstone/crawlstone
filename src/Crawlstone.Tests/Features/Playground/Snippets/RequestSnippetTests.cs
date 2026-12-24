using System.Text.Json;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Features.Searching;
using Crawlstone.Engine.Infrastructure.Json;
using Crawlstone.Features.Playground.Drafts;
using Crawlstone.Features.Playground.Snippets;
using Crawlstone.Tests.Features.Playground.Support;

namespace Crawlstone.Tests.Features.Playground.Snippets;

public class RequestSnippetTests : UnitTestBase
{
    private static readonly Uri Host = new("https://crawlstone.example/");

    private PlaygroundTestData Playground => Data.Of<PlaygroundTestData>();

    private ScrapeRequest Plain =>
        new()
        {
            Url = new Uri(Playground.Address)
        };

    [Fact]
    public void Given_A_Plain_Scrape_The_Body_Holds_The_Url_Alone()
    {
        // Act
        var json = RequestJson.Of(Plain);

        // Assert
        json.ReplaceLineEndings("").Replace(" ", "").Should().Be($$"""{"url":"{{Playground.Address}}"}""");
    }

    [Fact]
    public void Given_A_Scrape_With_Options_The_Body_Reads_Back_As_The_Same_Request()
    {
        // Arrange
        var draft = new ScrapeDraft
        {
            Url = Playground.Address,
            MainOnly = false,
            Fresh = true,
            Headers = $"X-Note: {Playground.Text}",
            Country = "at"
        };

        draft.Formats.Add(ResultFormat.Links);
        draft.Actions.Add(new ActionDraft(ActionKind.Script) { Text = "a('\"\"\"\"')" });
        var request = draft.Read(new DraftProblems());

        // Act
        var read = JsonSerializer.Deserialize<ScrapeRequest>(RequestJson.Of(request), CrawlstoneJson.Options);

        // Assert
        read.Should().BeEquivalentTo(request, options => options.RespectingRuntimeTypes());
    }

    [Fact]
    public void Given_A_Search_That_Scrapes_The_Body_Says_So()
    {
        // Arrange
        var request = new SearchRequest
        {
            Query = Playground.Query,
            Scrape = new ScrapeOptions()
        };

        // Act
        var read = JsonSerializer.Deserialize<SearchRequest>(RequestJson.Of(request), CrawlstoneJson.Options)!;

        // Assert
        read.Query.Should().Be(Playground.Query);
        read.Scrape.Should().BeEquivalentTo(new ScrapeOptions());
    }

    [Fact]
    public void The_Curl_Command_Calls_This_Crawlstone_With_A_Placeholder_For_The_Key()
    {
        // Act
        var curl = RequestSnippet.Of(Plain, Host).Curl;

        // Assert
        curl.Should().StartWith("curl -X POST 'https://crawlstone.example/api/v1/scrape' \\");
        curl.Should().Contain("-H 'Authorization: Bearer YOUR_API_KEY'");
        curl.Should().Contain(Playground.Address);
    }

    [Fact]
    public void Given_A_Single_Quote_The_Shell_Still_Reads_One_Argument()
    {
        // Arrange
        var request = Plain with
        {
            Browser = new BrowserOptions
            {
                WaitForSelector = "[title='; rm -rf /']"
            }
        };

        // Act
        var curl = RequestSnippet.Of(request, Host).Curl;

        // Assert
        curl.Should().Contain(@"[title='\''; rm -rf /'\'']");
    }

    [Fact]
    public void Given_Quotes_In_A_Row_The_Csharp_String_Has_More_Around_It()
    {
        // Arrange
        var snippet = new RequestSnippet(Host, "{ \"a\": \"\"\"\"\" }", 60_000);

        // Act
        var code = snippet.CSharp;

        // Assert
        code.Should().Contain($"const string body = {new string('"', 6)}{Environment.NewLine}");
        code.Should().Contain("TimeSpan.FromSeconds(70)");
    }
}
