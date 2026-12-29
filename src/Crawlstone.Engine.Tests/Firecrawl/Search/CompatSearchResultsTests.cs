using System.Text.Json;
using System.Text.Json.Nodes;
using Crawlstone.Engine.Content.Results;
using Crawlstone.Engine.Firecrawl.Scrape;
using Crawlstone.Engine.Firecrawl.Search;
using Crawlstone.Engine.Infrastructure.Json;
using Crawlstone.Engine.Scrape.Files;
using Crawlstone.Engine.Scrape.Results;
using Crawlstone.Engine.Search.Options;
using Crawlstone.Engine.Search.Requests;
using Crawlstone.Engine.Search.Results;
using Crawlstone.Engine.Tests.Firecrawl.Support;

namespace Crawlstone.Engine.Tests.Firecrawl.Search;

public class CompatSearchResultsTests : UnitTestBase
{
    private const string Url = "https://shop.example/a";

    private static readonly CompatDocuments Documents = new("https://crawlstone.example");

    private CompatTestData Compat => Data.Of<CompatTestData>();

    // Everything a page can hold but outputs of actions, which a search refuses
    private ScrapeResult Page => Compat.Result with
    {
        Markdown = "# Zirbe",
        Html = "<h1>Zirbe</h1>",
        RawHtml = "<html></html>",
        RawBase64 = [1, 2, 3],
        Links = [new PageLink(Url, "Zirbe")],
        Images = [new PageImage(Url, "Zirbe")],
        Emails = ["holz@shop.example"],
        PhoneNumbers = ["+43512123456"],
        Attributes = [new PageAttribute("li", "data-id", ["1"])],
        Json = JsonSerializer.SerializeToElement(1),
        Pages = [new DocumentPage(1, "# Zirbe")],
        Summary = "Holz",
        Answer = "Zehn Euro",
        Highlights = "Ein Brett kostet zehn Euro.",
        Screenshot = new BlobLink($"/files/{Compat.Token}", DateTimeOffset.UnixEpoch),
        Warnings = ["Cut"]
    };

    [Fact]
    public void Given_A_Scraped_Hit_It_Has_Every_Field_Of_The_Document()
    {
        // Arrange
        var found = new SearchResult { Web = [new WebHit(1, Url, "Zirbe", null, Page: Page)], Provider = default };
        var search = new MappedSearch(new SearchRequest { Query = "zirbe" }, [], SortsByDate: false, []);

        // Act
        var answer = new CompatSearchResults(Documents).Of(Guid.Empty, found, search);

        // Assert
        var document = JsonOf(Documents.Of(Page, Url, []));
        var hit = JsonOf(answer.Data.Web!.Single());
        var unset = typeof(CompatDocument).GetProperties()
            .Select(property => JsonNamingPolicy.CamelCase.ConvertName(property.Name))
            .Where(name => document[name] is null);

        unset.Should().Equal("actions");
        foreach (var (name, value) in document) JsonNode.DeepEquals(hit[name], value).Should().BeTrue(name);
    }

    private static JsonObject JsonOf<T>(T value) =>
        JsonSerializer.SerializeToNode(value, CrawlstoneJson.Options)!.AsObject();
}
