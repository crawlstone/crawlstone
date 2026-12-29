using System.Text.Json;
using Crawlstone.Engine.Firecrawl.Endpoints;
using Crawlstone.Engine.Tests.Firecrawl.Support;
using Crawlstone.Engine.Tests.Scrape.Support;

namespace Crawlstone.Engine.Tests.Firecrawl.Endpoints;

public class GetParseFormatsEndpointTests(ScrapingFixture fixture) : CompatTestBase(fixture)
{
    [Fact]
    public async Task Lists_Each_Format_As_Firecrawls_Clients_Read_It()
    {
        // Act
        var result = await GetAsync(GetParseFormatsEndpoint.Route);

        // Assert
        var body = Body(result);
        var formats = body["data"]!["formats"]!.AsArray();
        body["success"]!.GetValue<bool>().Should().BeTrue();
        formats.Select(format => format!["format"]!.GetValue<string>())
            .Should().Equal("pdf", "docx", "xlsx", "pptx", "html", "csv", "txt", "md", "json", "xml");

        var html = formats[4]!;
        html["kind"]!.GetValue<string>().Should().Be("document");
        html["available"]!.GetValue<bool>().Should().BeTrue();
        html["extensions"].Deserialize<string[]>().Should().StartWith(".html");
        html["mimeTypes"].Deserialize<string[]>().Should().StartWith("text/html");
        result.Context.Response.Headers.CacheControl.ToString().Should().Be("private, max-age=3600");
    }
}
