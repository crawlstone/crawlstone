using System.Text.Json;
using System.Text.Json.Nodes;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Firecrawl.Endpoints;
using Crawlstone.Engine.Tests.Activity.Support;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Infrastructure.Errors.Support;
using Crawlstone.Engine.Tests.Proxies.Support;
using Crawlstone.Engine.Tests.Search.Support;
using Crawlstone.Engine.Tests.Testing.Http;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Firecrawl.Endpoints;

public class PostCompatSearchEndpointTests(SearchingFixture fixture) : SearchingTestBase(fixture)
{
    private IssuedApiKey? _key;

    [Fact]
    public async Task Answers_In_Firecrawls_Shape_With_Only_The_Sources_Asked_For()
    {
        // Arrange
        Fixture.SearXngAnswers(Searching.Query, ProviderAnswers.SearXng(
            ProviderAnswers.SearXngHit("https://a.test/1", Searching.Title, Searching.Text)));

        // Act
        var result = await SearchAsync(new { query = Searching.Query }, 200);

        // Assert
        var body = Body(result);
        body["success"]!.GetValue<bool>().Should().BeTrue();
        body["id"]!.GetValue<Guid>().Should().NotBeEmpty();
        body["creditsUsed"]!.GetValue<int>().Should().Be(1);
        body["warning"].Should().BeNull();
        body["data"]!.AsObject().Select(member => member.Key).Should().Equal("web");
        body["data"]!["web"]![0]!.AsObject().Select(member => member.Key)
            .Should().BeEquivalentTo("url", "title", "description", "position");
    }

    [Fact]
    public async Task Given_A_Source_Without_A_Hit_Its_List_Is_Empty()
    {
        // Act
        var result = await SearchAsync(new { query = Searching.Query, sources = new[] { "news", "images" } }, 200);

        // Assert
        var data = Body(result)["data"]!.AsObject();
        data.Select(member => member.Key).Should().BeEquivalentTo("news", "images");
        data["news"]!.AsArray().Should().BeEmpty();
        data["images"]!.AsArray().Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Parameters_Crawlstone_Does_Not_Know_Each_Is_Named_In_The_Warning()
    {
        // Arrange
        var request = new
        {
            query = Searching.Query,
            lang = "de",
            highlights = true,
            sources = new[] { new { type = "web", filter = "x" } },
            scrapeOptions = new { formats = new[] { "markdown" }, teleport = 1 },
            integration = "quiet",
            origin = "quiet"
        };

        // Act
        var result = await SearchAsync(request, 200);

        // Assert
        var warning = Body(result)["warning"]!.GetValue<string>();
        warning.Should().Contain("`lang`");
        warning.Should().Contain("`highlights`");
        warning.Should().Contain("`sources[0].filter`");
        warning.Should().Contain("`scrapeOptions.teleport`");
        warning.Should().NotContain("integration");
        warning.Should().NotContain("origin");
    }

    [Theory]
    [InlineData("\"\"")]
    [InlineData("5")]
    [InlineData("{}")]
    public async Task Given_Header_Lines_As_Fields_They_Are_Named_Without_Their_Secrets(string value)
    {
        // Arrange
        var bearer = $"\"Authorization: Bearer {Searching.Key}\": {value}";
        var basic = $"\"Authorization=Basic {Searching.Key}\": {value}";
        var request = JsonNode.Parse(
            $$"""
            {
                "query": "{{Searching.Query}}",
                "sources": [{ "type": "web", {{bearer}} }],
                "categories": [{ "type": "pdf", {{bearer}} }],
                "scrapeOptions": { "formats": ["links"], {{bearer}} },
                {{bearer}}, {{basic}}
            }
            """)!;

        // Act
        var result = await SearchAsync(request, 200);
        var record = await Host.WaitForRecordAsync(result.RequestId, Ct);

        // Assert
        record.Warnings.Should().Equal(
            "Crawlstone does not support `scrapeOptions.Authorization…` and ignored it.",
            "Crawlstone does not support `categories[0].Authorization…` and ignored it.",
            "Crawlstone does not support `sources[0].Authorization…` and ignored it.",
            "Crawlstone does not support `Authorization…` and ignored it.");
        result.ReadAsText().Should().NotContain(Searching.Key);
        JsonSerializer.Serialize(record).Should().NotContain(Searching.Key);
    }

    [Fact]
    public async Task Given_A_Header_Line_As_A_Name_No_Log_Line_And_No_Span_Holds_Its_Secret()
    {
        // Arrange
        using var spans = new SpanRecorder();
        var headers = new Dictionary<string, int> { [$"Authorization: Bearer {Searching.Key}"] = 5 };
        var scrapeOptions = new { formats = new[] { "markdown" }, headers };

        // Act
        await SearchAsync(new { query = Searching.Query, scrapeOptions }, 400);

        // Assert
        spans.Text.Should().NotContain(Searching.Key);
        Fixture.Logs.Text.Should().Contain(PostCompatSearchEndpoint.Route);
        Fixture.Logs.Text.Should().NotContain(Searching.Key);
    }

    [Theory]
    [InlineData("""{ }""", "query")]
    [InlineData("""{ "query": "  ", "categories": ["pdf"] }""", "query")]
    [InlineData("""{ "query": "a", "limit": 101 }""", "limit")]
    [InlineData("""{ "query": "a", "sources": ["papers"] }""", "sources[0]")]
    [InlineData("""{ "query": "a", "categories": ["developer"] }""", "categories[0]")]
    [InlineData("""{ "query": "a", "categories": ["github"], "includeDomains": ["a.test"] }""", "includeDomains")]
    [InlineData("""{ "query": "a", "includeDomains": ["a.test"], "excludeDomains": ["A.test"] }""", "includeDomains")]
    [InlineData("""{ "query": "a", "includeDomains": ["a.test."], "excludeDomains": ["a.test"] }""", "includeDomains")]
    [InlineData(
        """{ "query": "a", "categories": ["github"], "includeDomains": ["github.com", "https://a.test"] }""",
        "includeDomains")]
    [InlineData("""{ "query": "a", "date": { } }""", "date")]
    [InlineData("""{ "query": "a", "date": { "from": "2026-02-02", "to": "2026-02-01" } }""", "date")]
    [InlineData("""{ "query": "a", "tbs": "qdr:n" }""", "tbs")]
    [InlineData("""{ "query": "a", "tbs": "qdr:d", "date": { "from": "2026-01-01" } }""", "date")]
    [InlineData("""{ "query": "a", "timeout": 1 }""", "timeout")]
    [InlineData("""{ "query": "a", "country": "Austria" }""", "country")]
    [InlineData("""{ "query": "a", "sources": [{ "type": "web", "location": 1 }] }""", "sources[0].location")]
    [InlineData(
        """{ "query": "a", "scrapeOptions": { "formats": ["branding"] } }""", "scrapeOptions.formats[0]")]
    [InlineData(
        """{ "query": "a", "scrapeOptions": { "formats": ["markdown"], "timeout": 1 } }""", "scrapeOptions.timeout")]
    [InlineData(
        """{ "query": "a", "scrapeOptions": { "formats": ["markdown"], "actions": [{ "type": "scrape" }] } }""",
        "scrapeOptions.actions")]
    [InlineData(
        """{ "query": "a", "scrapeOptions": { "formats": ["markdown"], "headers": { "Cookie": "a=b" } } }""",
        "scrapeOptions.headers")]
    [InlineData(
        """{ "query": "a", "scrapeOptions": { "formats": ["markdown"], "headers": { "authorization": "a" } } }""",
        "scrapeOptions.headers")]
    public async Task Given_A_Broken_Request_The_Refusal_Names_The_Field(string request, string field)
    {
        // Act
        var result = await SearchAsync(JsonNode.Parse(request)!, 400);

        // Assert
        result.Assert.CompatRefusal(field);
    }

    [Fact]
    public async Task Given_A_Country_Alone_It_Has_An_Effect_With_SearXng()
    {
        // Act
        var result = await SearchAsync(new { query = Searching.Query, country = "AT" }, 200);

        // Assert
        Body(result)["warning"].Should().BeNull();
    }

    [Theory]
    [InlineData("Vienna,Austria", "just `AT` counted")]
    [InlineData("Atlantis", "Crawlstone knows no country for it")]
    public async Task Given_A_Location_And_SearXng_The_Warning_Tells_What_Counted(string location, string expected)
    {
        // Act
        var result = await SearchAsync(new { query = Searching.Query, location }, 200);

        // Assert
        var warning = Body(result)["warning"]!.GetValue<string>();
        warning.Should().StartWith("SearXNG searched ");
        warning.Should().Contain(expected);
    }

    [Fact]
    public async Task Given_A_Location_And_Serper_Answering_Instead_No_Warning_Speaks_Of_It()
    {
        // Arrange
        var organic = new[] { new { link = "https://a.test/", title = Searching.Title } };
        Fixture.SearXngAnswers(Searching.Query, ProviderAnswers.SearXngWithout("duckduckgo"));
        Fixture.BraveAnswers(Searching.Query, SiteAnswers.Status(500));
        Fixture.SerperAnswers(Searching.Query, ProviderAnswers.Json(new { searchParameters = new { }, organic }));

        // Act
        var result = await SearchAsync(new { query = Searching.Query, location = "Vienna,Austria" }, 200);

        // Assert
        var warning = Body(result)["warning"]!.GetValue<string>();
        warning.Should().Contain("Serper answered for web instead.");
        warning.Should().NotContain("location");
    }

    [Fact]
    public async Task Given_A_Location_The_Request_Log_Keeps_It()
    {
        // Act
        var result = await SearchAsync(new { query = Searching.Query, location = "Vienna,Austria" }, 200);
        var record = await Host.WaitForRecordAsync(result.RequestId, Ct);

        // Assert
        record.Options.Should().Contain("\"location\":\"Vienna,Austria\"");
    }

    [Fact]
    public async Task Given_A_Location_Longer_Than_Any_Place_It_Is_Refused()
    {
        // Act
        var result = await SearchAsync(new { query = Searching.Query, location = new string('a', 201) }, 400);

        // Assert
        result.Assert.CompatRefusal("location");
    }

    [Fact]
    public async Task Given_A_Refused_Request_The_Log_Keeps_Its_Query()
    {
        // Act
        var result = await SearchAsync(new { query = Searching.Query, limit = 0 }, 400);
        var record = await Host.WaitForRecordAsync(result.RequestId, Ct);

        // Assert
        record.Kind.Should().Be(RequestKind.Search);
        record.Outcome.Should().Be(RequestOutcome.Failed);
        record.Target.Should().Be(Searching.Query);
    }

    [Fact]
    public async Task Given_Sorting_By_Date_The_Newest_News_Come_First()
    {
        // Arrange
        Fixture.SearXngAnswers(Searching.Query, ProviderAnswers.SearXng(
            new { url = "https://a.test/undated", title = "A" },
            new { url = "https://a.test/old", title = "B", publishedDate = "2025-01-01" },
            new { url = "https://a.test/new", title = "C", publishedDate = "2026-01-01" }));

        // Act
        var result = await SearchAsync(
            new { query = Searching.Query, sources = new[] { "news" }, tbs = "sbd:1" }, 200);

        // Assert
        var news = Body(result)["data"]!["news"]!.AsArray();
        news.Select(hit => hit!["url"]!.GetValue<string>()).Should()
            .Equal("https://a.test/new", "https://a.test/old", "https://a.test/undated");
        news.Select(hit => hit!["position"]!.GetValue<int>()).Should().Equal(1, 2, 3);
    }

    [Fact]
    public async Task Given_Zero_Data_Retention_Nothing_Is_Cached_And_The_Warning_Tells()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html($"<main><p>{Searching.Text}</p></main>"));
        Fixture.SearXngAnswers(
            Searching.Query, ProviderAnswers.SearXng(ProviderAnswers.SearXngHit(site.Url("/").AbsoluteUri)));
        var request = new
        {
            query = Searching.Query,
            zeroDataRetention = true,
            scrapeOptions = new { formats = new[] { "markdown" } }
        };
        await SearchAsync(request, 200);

        // Act
        var result = await SearchAsync(request, 200);

        // Assert
        var body = Body(result);
        body["creditsUsed"]!.GetValue<int>().Should().Be(2);
        body["data"]!["web"]![0]!["metadata"]!["cacheState"]!.GetValue<string>().Should().Be("miss");
        body["warning"]!.GetValue<string>().Should().Contain("request log");
    }

    [Fact]
    public async Task Given_Hits_To_Scrape_In_Lockdown_Their_Sites_Never_Hear_Of_The_Search()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html($"<main><p>{Searching.Text}</p></main>"));
        Fixture.SearXngAnswers(
            Searching.Query, ProviderAnswers.SearXng(ProviderAnswers.SearXngHit(site.Url("/").AbsoluteUri)));
        var request = new
        {
            query = Searching.Query,
            scrapeOptions = new { formats = new[] { "markdown" }, lockdown = true }
        };

        // Act
        var result = await SearchAsync(request, 200);

        // Assert
        Body(result)["warning"]!.GetValue<string>().Should().Contain("Could not scrape");
        site.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Another_Content_Type_The_Body_Is_Read_As_Json()
    {
        // Arrange
        var key = await IssueKeyAsync();

        // Act & Assert
        await Host.Scenario(scenario =>
        {
            scenario.Post.Text($$"""{ "query": "{{Searching.Query}}" }""").ToUrl(PostCompatSearchEndpoint.Route);
            scenario.WithBearer(key.Secret);
            scenario.StatusCodeShouldBe(200);
        });
    }

    [Fact]
    public async Task Given_A_Page_Found_By_Two_Sources_It_Counts_One_Credit()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html($"<main><p>{Searching.Text}</p></main>"));
        Fixture.SearXngAnswers(
            Searching.Query, ProviderAnswers.SearXng(ProviderAnswers.SearXngHit(site.Url("/").AbsoluteUri)));
        var request = new
        {
            query = Searching.Query,
            sources = new[] { "web", "news" },
            scrapeOptions = new { formats = new[] { "markdown" } }
        };

        // Act
        var result = await SearchAsync(request, 200);

        // Assert
        var body = Body(result);
        body["data"]!["web"]![0]!["markdown"]!.GetValue<string>().Should().Contain(Searching.Text);
        body["data"]!["news"]![0]!["markdown"]!.GetValue<string>().Should().Contain(Searching.Text);
        body["creditsUsed"]!.GetValue<int>().Should().Be(2);
    }

    private async Task<IScenarioResult> SearchAsync(object request, int status)
    {
        var key = _key ??= await IssueKeyAsync();
        return await Host.Scenario(scenario =>
        {
            scenario.Post.Json(request).ToUrl(PostCompatSearchEndpoint.Route);
            scenario.WithBearer(key.Secret);
            scenario.StatusCodeShouldBe(status);
        });
    }
}
