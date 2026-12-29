using System.Text.Json;
using Crawlstone.Engine.Firecrawl.Requests;
using Crawlstone.Engine.Firecrawl.Scrape;
using Crawlstone.Engine.Firecrawl.Search;
using Crawlstone.Engine.Search.Requests;
using Crawlstone.Engine.Tests.Firecrawl.Support;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Firecrawl.Search;

public class CompatSearchMapperTests : UnitTestBase
{
    private static readonly DateTimeOffset Now = new(2026, 11, 20, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Given_Nothing_Set_The_Defaults_Are_Those_Of_The_Native_Api()
    {
        // Act
        var search = await MapAsync("""{ "query": "zirbe" }""");

        // Assert
        search.Request.Should().BeEquivalentTo(new SearchRequest { Query = "zirbe" });
        search.Warnings.Should().BeEmpty();
    }

    [Theory]
    [InlineData("qdr:h", TimeRangePreset.Day)]
    [InlineData("qdr:d", TimeRangePreset.Day)]
    [InlineData("qdr:w", TimeRangePreset.Week)]
    [InlineData("qdr:m", TimeRangePreset.Month)]
    [InlineData("sbd:1,qdr:y", TimeRangePreset.Year)]
    public async Task Given_An_Age_It_Is_A_Preset(string tbs, TimeRangePreset preset)
    {
        // Act
        var search = await MapAsync($$"""{ "query": "a", "tbs": "{{tbs}}" }""");

        // Assert
        search.Request.TimeRange.Should().Be(new TimeRange(preset));
    }

    [Theory]
    [InlineData("""{ "query": "a", "tbs": "cdr:1,cd_min:1/2/2026,cd_max:3/4/2026" }""", "2026-03-04")]
    [InlineData("""{ "query": "a", "tbs": "cdr:1,cd_min:1/2/2026" }""", "2026-11-20")]
    [InlineData("""{ "query": "a", "date": { "from": "2026-01-02", "to": "2026-03-04" } }""", "2026-03-04")]
    [InlineData("""{ "query": "a", "date": { "to": "2026-03-04" } }""", "2026-03-04", "1970-01-01")]
    [InlineData("""{ "query": "a", "tbs": "cdr:1,cd_max:3/4/2026" }""", "2026-03-04", "1970-01-01")]
    public async Task Given_Days_They_Are_The_Range(string sent, string last, string first = "2026-01-02")
    {
        // Act
        var search = await MapAsync(sent);

        // Assert
        search.Request.TimeRange.Should().Be(new TimeRange(null, DateOnly.Parse(first), DateOnly.Parse(last)));
    }

    [Theory]
    [InlineData("Vienna,Vienna,Austria", "AT")]
    [InlineData("Germany", "DE")]
    [InlineData("at", "AT")]
    [InlineData("Wien, Österreich", "AT")]
    [InlineData("Köln,Deutschland", "DE")]
    [InlineData("Milano, Italia", "IT")]
    [InlineData("Praha, česko", "CZ")]
    [InlineData("Atlantis", null)]
    [InlineData("San Francisco, CA", null)]
    public async Task Given_A_Location_It_Is_Kept_With_Its_Country(string location, string? country)
    {
        // Act
        var search = await MapAsync($$"""{ "query": "a", "location": "{{location}}" }""");

        // Assert
        search.Request.Country.Should().Be(country);
        search.Request.Location.Should().Be(location);
        search.Warnings.Should().NotContain(warning => warning.Contains("location"));
    }

    [Theory]
    [InlineData("Zürich, Schweiz")]
    [InlineData("Genève, Suisse")]
    [InlineData("Lugano, Svizzera")]
    public async Task Given_A_Country_In_Any_Of_Its_Languages_It_Is_Known(string location)
    {
        // Act
        var search = await MapAsync($$"""{ "query": "a", "location": "{{location}}" }""");

        // Assert
        search.Request.Country.Should().Be("CH");
    }

    [Fact]
    public async Task Given_A_Country_And_A_Location_The_Country_Is_The_One_Sent()
    {
        // Act
        var search = await MapAsync("""{ "query": "a", "country": "DE", "location": "Vienna,Austria" }""");

        // Assert
        search.Request.Country.Should().Be("DE");
        search.Request.Location.Should().Be("Vienna,Austria");
    }

    [Theory]
    [InlineData("AT", "de")]
    [InlineData("at", "de")]
    [InlineData("US", "en")]
    [InlineData("BR", "pt-BR")]
    public async Task Given_A_Country_It_Is_Searched_In_Its_Language(string country, string language)
    {
        // Act
        var search = await MapAsync($$"""{ "query": "a", "country": "{{country}}" }""");

        // Assert
        search.Request.Country.Should().Be(country);
        search.Request.Language.Should().Be(language);
        search.Warnings.Should().BeEmpty();
    }

    [Theory]
    [InlineData("CH", "de")]
    [InlineData("BE", "nl")]
    [InlineData("CA", "en")]
    public async Task Given_A_Country_Of_Several_Languages_The_Warning_Names_The_One_Used(
        string country, string language)
    {
        // Act
        var search = await MapAsync($$"""{ "query": "a", "country": "{{country}}" }""");

        // Assert
        search.Request.Language.Should().Be(language);
        search.Warnings.Should().ContainSingle();
        search.Warnings[0].Should().Contain($"`{country}` in `{language}`");
    }

    [Fact]
    public async Task Given_A_Country_Without_A_Known_Language_None_Is_Made_Up()
    {
        // Act
        var search = await MapAsync("""{ "query": "a", "country": "AQ" }""");

        // Assert
        search.Request.Country.Should().Be("AQ");
        search.Request.Language.Should().BeNull();
    }

    [Theory]
    [InlineData("""["github"]""", "a", "github.com")]
    [InlineData("""[{ "type": "pdf" }]""", "a filetype:pdf", null)]
    public async Task Given_A_Category_The_Search_Is_Narrowed(string categories, string query, string? domain)
    {
        // Act
        var search = await MapAsync($$"""{ "query": "a", "categories": {{categories}} }""");

        // Assert
        search.Request.Query.Should().Be(query);
        string[] domains = domain is null ? [] : [domain];
        search.Request.IncludeDomains.Should().Equal(domains);
    }

    [Theory]
    [InlineData("sources", """["web", "alexandria"]""", "alexandria")]
    [InlineData("sources", """[{ "type": "skills" }, { "type": "web" }]""", "skills")]
    [InlineData("categories", """["developer", "pdf"]""", "developer")]
    [InlineData("categories", """["pdf", { "type": "gov" }]""", "gov")]
    public async Task Given_One_Crawlstone_Lacks_Beside_Another_It_Is_Left_Out(
        string field, string sent, string missing)
    {
        // Act
        var search = await MapAsync($$"""{ "query": "a", "{{field}}": {{sent}} }""");

        // Assert
        search.Request.Sources.Should().Equal(SearchSource.Web);
        search.Warnings.Should().Equal($"Crawlstone does not support `{missing}` in `{field}` and left it out.");
    }

    [Theory]
    [InlineData("""["github"]""", """["gist.github.com", "a.test"]""", "gist.github.com")]
    [InlineData("""["research"]""", """["gov", "arxiv.org"]""", "arxiv.org,ncbi.nlm.nih.gov")]
    [InlineData("""["pdf"]""", """["a.test"]""", "a.test")]
    [InlineData("""["github"]""", """["GitHub.com."]""", "github.com")]
    public async Task Given_A_Category_And_Domains_The_Search_Is_Narrowed_To_What_Both_Hold(
        string categories, string domains, string expected)
    {
        // Act
        var search = await MapAsync(
            $$"""{ "query": "a", "categories": {{categories}}, "includeDomains": {{domains}} }""");

        // Assert
        search.Request.IncludeDomains.Should().Equal(expected.Split(','));
    }

    [Fact]
    public async Task Given_A_Longer_Timeout_Than_Crawlstone_Takes_It_Is_Cut_With_A_Warning()
    {
        // Act
        var search = await MapAsync("""{ "query": "a", "timeout": 600000 }""");

        // Assert
        search.Request.TimeoutMs.Should().Be(300_000);
        search.Warnings.Should().ContainSingle();
        search.Warnings[0].Should().Contain("`timeout`");
    }

    [Fact]
    public async Task Given_Options_That_Ask_For_What_Is_Done_Anyway_There_Is_No_Warning()
    {
        // Arrange
        const string sent =
            """
            {
              "query": "a", "lane": "instant", "toolDetail": "compact", "domainTools": false, "enrichment": false,
              "highlights": false
            }
            """;

        // Act
        var search = await MapAsync(sent);

        // Assert
        search.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Time_For_The_Web_Alone_Images_Do_Not_Contradict_It()
    {
        // Act
        var search = await MapAsync(
            """{ "query": "a", "sources": [{ "type": "web", "tbs": "qdr:d" }, "images"] }""");

        // Assert
        search.Request.TimeRange.Should().Be(new TimeRange(TimeRangePreset.Day));
        search.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Images_Alone_Their_Own_Time_And_Place_Count()
    {
        // Act
        var search = await MapAsync(
            """{ "query": "a", "sources": [{ "type": "images", "tbs": "qdr:d", "location": "Austria" }] }""");

        // Assert
        search.Request.Location.Should().Be("Austria");
        search.Request.TimeRange.Should().Be(new TimeRange(TimeRangePreset.Day));
        search.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Time_For_Images_Beside_The_Web_The_Answer_Says_It_Was_Ignored()
    {
        // Act
        var search = await MapAsync(
            """{ "query": "a", "sources": ["web", { "type": "images", "tbs": "qdr:d" }] }""");

        // Assert
        search.Request.TimeRange.Should().BeNull();
        search.Warnings.Should().ContainSingle();
        search.Warnings[0].Should().Contain("`tbs`");
    }

    [Fact]
    public async Task Given_Sources_That_Differ_In_Their_Time_The_Shared_One_Counts()
    {
        // Arrange
        const string sent =
            """{ "query": "a", "tbs": "qdr:y", "sources": [{ "type": "web", "tbs": "qdr:d" }, "news"] }""";

        // Act
        var search = await MapAsync(sent);

        // Assert
        search.Request.TimeRange.Should().Be(new TimeRange(TimeRangePreset.Year));
        search.Warnings.Should().ContainSingle();
    }

    [Theory]
    [InlineData("""{ "query": "a", "threatProtection": { "mode": "normal" } }""")]
    [InlineData(
        """
        {
          "query": "a",
          "scrapeOptions": { "formats": ["links"], "threatProtection": { "mode": "normal" }, "origin": "sdk" }
        }
        """)]
    public async Task Given_Addresses_To_Block_The_Warning_Tells_That_None_Is(string sent)
    {
        // Act
        var search = await MapAsync(sent);

        // Assert
        search.Warnings.Should().Equal("Crawlstone does not support `threatProtection` and ignored it.");
    }

    [Theory]
    [InlineData("""{ "query": "a", "enterprise": ["zdr"], "scrapeOptions": { "formats": ["markdown"] } }""")]
    [InlineData("""{ "query": "a", "scrapeOptions": { "formats": ["markdown"], "zeroDataRetention": true } }""")]
    public async Task Given_A_Wish_For_No_Retention_The_Hits_Are_Not_Cached(string sent)
    {
        // Act
        var search = await MapAsync(sent);

        // Assert
        search.Request.Scrape!.Cache.Store.Should().BeFalse();
        search.Warnings.Should().NotBeEmpty();
    }

    [Theory]
    [InlineData("""{ "query": "a" }""")]
    [InlineData("""{ "query": "a", "scrapeOptions": null }""")]
    [InlineData("""{ "query": "a", "scrapeOptions": { "formats": [] } }""")]
    public async Task Given_No_Format_No_Hit_Is_Scraped(string sent)
    {
        // Act
        var search = await MapAsync(sent);

        // Assert
        search.Request.Scrape.Should().BeNull();
        search.Warnings.Should().BeEmpty();
    }

    private Task<MappedSearch> MapAsync(string json)
    {
        var sent = CompatJson.Read<CompatSearchRequest>(JsonDocument.Parse(json).RootElement, path: "");
        var mapper = new CompatSearchMapper(
            new CompatOptionsMapper(new CompatProxies(new OptionsMapping().Proxies)), new FakeTimeProvider(Now));

        return mapper.MapAsync(sent, Ct);
    }
}
