using System.Text.Json;
using Flint.Features.Compat.Requests;
using Flint.Features.Searching;
using Flint.Tests.Features.Compat.Support;
using Microsoft.Extensions.Time.Testing;

namespace Flint.Tests.Features.Compat.Requests;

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
    public async Task Given_Days_They_Are_The_Range(string sent, string last)
    {
        // Act
        var search = await MapAsync(sent);

        // Assert
        search.Request.TimeRange.Should().Be(new TimeRange(null, new(2026, 1, 2), DateOnly.Parse(last)));
    }

    [Theory]
    [InlineData("Vienna,Vienna,Austria", "AT")]
    [InlineData("Germany", "DE")]
    [InlineData("ch", "CH")]
    [InlineData("Atlantis", null)]
    [InlineData("San Francisco, CA", null)]
    public async Task Given_A_Location_Only_Its_Country_Counts(string location, string? country)
    {
        // Act
        var search = await MapAsync($$"""{ "query": "a", "location": "{{location}}" }""");

        // Assert
        search.Request.Country.Should().Be(country);
        search.Warnings.Should().ContainSingle();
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
