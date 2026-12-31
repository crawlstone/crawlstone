using Crawlstone.Engine.Search.Providers;
using Crawlstone.Engine.Search.Requests;
using Crawlstone.Engine.Tests.Search.Support;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Search.Providers;

public class SearXngProviderTests : UnitTestBase
{
    private SearchingTestData Searching => Data.Of<SearchingTestData>();

    [Fact]
    public async Task Sends_The_Query_In_The_Body_Not_In_The_Address()
    {
        // Arrange
        string? sent = null;
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/search", async context =>
        {
            sent = (await context.Request.ReadFormAsync(Ct))["q"];
            await ProviderAnswers.SearXng()(context);
        });

        // Act
        await site.SearXng.SearchAsync(ProviderQueries.Of(Searching.Query), Ct);

        // Assert
        sent.Should().Be(Searching.Query);
        site.Loopback.Paths.Should().Equal("/search");
    }

    // Else the engines answer in the language of the server's country
    [Fact]
    public async Task Prefers_English_Where_No_Language_Is_Named()
    {
        // Arrange
        string? preferred = null;
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/search", async context =>
        {
            preferred = context.Request.Headers.AcceptLanguage;
            await ProviderAnswers.SearXng()(context);
        });

        // Act
        await site.SearXng.SearchAsync(ProviderQueries.Of(Searching.Query), Ct);

        // Assert
        preferred.Should().Be("en");
    }

    [Fact]
    public async Task Maps_Page_Time_Range_Language_And_Safe_Search()
    {
        // Arrange
        var form = new Dictionary<string, string>();
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/search", async context =>
        {
            var fields = await context.Request.ReadFormAsync(Ct);
            form = fields.ToDictionary(field => field.Key, field => $"{field.Value}");
            await ProviderAnswers.SearXng()(context);
        });

        var query = ProviderQueries.Of(Searching.Query, SearchSource.News) with
        {
            Page = 2,
            TimeRange = new(TimeRangePreset.Week),
            Country = "at",
            Language = "de",
            SafeSearch = true
        };

        // Act
        await site.SearXng.SearchAsync(query, Ct);

        // Assert
        form["format"].Should().Be("json");
        form["categories"].Should().Be("news");
        form["pageno"].Should().Be("2");
        form["time_range"].Should().Be("week");
        form["language"].Should().Be("de-AT");
        form["safesearch"].Should().Be("2");
    }

    [Theory]
    [InlineData("2026-11-19", "the last day")]
    [InlineData("2026-11-01", "the last month")]
    [InlineData("2024-01-01", "any time")]
    public async Task Given_Two_Dates_It_Asks_For_The_Time_That_Covers_Them(string from, string asked)
    {
        // Arrange
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/search", ProviderAnswers.SearXng());
        var range = new TimeRange(null, DateOnly.Parse(from), new(2026, 11, 20));

        // Act
        var result = await site.SearXng.SearchAsync(ProviderQueries.Of(Searching.Query) with { TimeRange = range }, Ct);

        // Assert
        result.Warnings.Should().ContainSingle();
        result.Warnings[0].Should().Contain(asked);
    }

    [Fact]
    public async Task Reads_The_Size_Of_An_Image()
    {
        // Arrange
        var image = new { url = "https://a.test/page", img_src = "https://a.test/a.jpg", resolution = "1500×1000" };
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/search", ProviderAnswers.SearXng(image));

        // Act
        var result = await site.SearXng.SearchAsync(ProviderQueries.Of(Searching.Query, SearchSource.Images), Ct);

        // Assert
        result.Hits.Should().ContainSingle();
        result.Hits[0].ImageUrl.Should().Be("https://a.test/a.jpg");
        result.Hits[0].ImageWidth.Should().Be(1500);
        result.Hits[0].ImageHeight.Should().Be(1000);
    }

    [Theory]
    [InlineData("""{"publishedDate":"2026-11-01T00:00:00","pubdate":"2026-11-01 00:00:00"}""", "2026-11-01T00:00:00")]
    [InlineData("""{"publishedDate":null,"pubdate":"il y a 2 jours","metadata":""}""", "il y a 2 jours")]
    [InlineData("""{"publishedDate":null,"engine":"bing news","metadata":"3 days ago | Fox News"}""", "3 days ago")]
    [InlineData("""{"engine":"bing news","metadata":"9 時間前 | 日本経済新聞"}""", "9 時間前")]
    [InlineData("""{"engine":"bing news","metadata":"٣ ساعات | الجزيرة"}""", "٣ ساعات")]
    [InlineData("""{"engine":"bing news","metadata":"5 Minuten"}""", null)]
    [InlineData("""{"engine":"bing news","metadata":"Fox News | Politics"}""", null)]
    [InlineData("""{"engine":"google news","metadata":"KLTV 7 | East Texas"}""", null)]
    [InlineData("""{"engine":"bing news","metadata":["odd"]}""", null)]
    public async Task Given_News_The_Date_Is_What_The_Engine_Says_Of_It(string hit, string? date)
    {
        // Arrange
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/search", SiteAnswers.Text($$"""{"results":[{{hit}}]}""", "application/json"));

        // Act
        var result = await site.SearXng.SearchAsync(ProviderQueries.Of(Searching.Query, SearchSource.News), Ct);

        // Assert
        result.Hits.Should().ContainSingle();
        result.Hits[0].Date.Should().Be(date);
    }

    [Theory]
    [InlineData("""{"title":"Holz \ud83e\udeb5 und \ud83e"}""", "Holz 🪵 und \ufffd")]
    [InlineData("""{"title":"\udeb5 Holz \\ud83e"}""", "\ufffd Holz \\ud83e")]
    [InlineData("""{"title":"Holz","pubdate":"gestern \ud83e"}""", "Holz")]
    public async Task Given_A_Text_Cut_Through_An_Emoji_The_Hits_Are_Read(string hit, string title)
    {
        // Arrange
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/search", SiteAnswers.Text($$"""{"results":[{{hit}}]}""", "application/json"));

        // Act
        var result = await site.SearXng.SearchAsync(ProviderQueries.Of(Searching.Query), Ct);

        // Assert
        result.Hits.Should().ContainSingle();
        result.Hits[0].Title.Should().Be(title);
    }

    [Theory]
    [InlineData("at", null, "SearXNG searches a country only together with a language")]
    [InlineData("at", "en-GB", "SearXNG took the country of `language`")]
    public async Task Given_A_Country_It_Can_Not_Ask_For_It_Says_So(string country, string? language, string problem)
    {
        // Arrange
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/search", ProviderAnswers.SearXng());
        var query = ProviderQueries.Of(Searching.Query) with
        {
            Country = country,
            Language = language
        };

        // Act
        var result = await site.SearXng.SearchAsync(query, Ct);

        // Assert
        result.CountryProblem.Should().Be(problem);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(null, "de-AT")]
    [InlineData("at", "de")]
    [InlineData("AT", "de-at")]
    public async Task Given_A_Country_It_Asks_For_There_Is_No_Problem(string? country, string? language)
    {
        // Arrange
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/search", ProviderAnswers.SearXng());
        var query = ProviderQueries.Of(Searching.Query) with
        {
            Country = country,
            Language = language
        };

        // Act
        var result = await site.SearXng.SearchAsync(query, Ct);

        // Assert
        result.Warnings.Should().BeEmpty();
        result.CountryProblem.Should().BeNull();
    }

    [Fact]
    public async Task Given_No_Hit_And_A_Refused_Engine_It_Says_So()
    {
        // Arrange
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/search", ProviderAnswers.SearXngWithout("duckduckgo"));

        // Act
        var result = await site.SearXng.SearchAsync(ProviderQueries.Of(Searching.Query), Ct);

        // Assert
        result.Hits.Should().BeEmpty();
        result.HasFailedEngines.Should().BeTrue();
    }

    [Theory]
    [InlineData(new[] { "google", "mwmbl" }, "duckduckgo", 0, true)]
    [InlineData(new[] { "google", "mwmbl", "brave" }, "google", 0, true)]
    [InlineData(new[] { "google", "mwmbl" }, "google", 0, false)]
    [InlineData(new[] { "google" }, "google", 0, false)]
    [InlineData(new[] { "google", "mwmbl" }, "duckduckgo", 61, false)]
    public async Task Given_No_Hit_It_Knows_Whether_Most_Engines_That_Work_Did_Answer(
        string[] working, string refused, int minutesLater, bool doAnswer)
    {
        // Arrange
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/search", ProviderAnswers.SearXngFoundBy(working, "duckduckgo"));
        await site.SearXng.SearchAsync(ProviderQueries.Of(Searching.Query), Ct);
        site.Loopback.Answer("/search", ProviderAnswers.SearXngWithout(refused));
        site.Clock.Advance(TimeSpan.FromMinutes(minutesLater));

        // Act
        var result = await site.SearXng.SearchAsync(ProviderQueries.Of(Searching.Query), Ct);

        // Assert
        result.HasFailedEngines.Should().BeTrue();
        result.DoMostEnginesAnswer.Should().Be(doAnswer);
    }

    [Fact]
    public async Task Given_No_Hit_In_A_Time_Range_Engines_Of_Other_Searches_Dont_Count()
    {
        // Arrange
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/search", ProviderAnswers.SearXngFoundBy(["google", "mwmbl"], "duckduckgo"));
        await site.SearXng.SearchAsync(ProviderQueries.Of(Searching.Query), Ct);
        site.Loopback.Answer("/search", ProviderAnswers.SearXngWithout("duckduckgo"));
        var lastWeek = ProviderQueries.Of(Searching.Query) with
        {
            TimeRange = new(TimeRangePreset.Week)
        };

        // Act
        var result = await site.SearXng.SearchAsync(lastWeek, Ct);

        // Assert
        result.DoMostEnginesAnswer.Should().BeFalse();
    }

    [Theory]
    [InlineData("""{"results":null}""", "answered without results")]
    [InlineData("""{"results":{}}""", "answered with something Crawlstone can't read")]
    [InlineData("""{"results":[7]}""", "answered with something Crawlstone can't read")]
    [InlineData("""[]""", "answered with something Crawlstone can't read")]
    [InlineData("null", "answered with something Crawlstone can't read")]
    public async Task Given_Json_Of_Another_Shape_It_Is_A_Bad_Response(string answer, string detail)
    {
        // Arrange
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/search", SiteAnswers.Text(answer, "application/json"));

        // Act
        var search = () => site.SearXng.SearchAsync(ProviderQueries.Of(Searching.Query), Ct);

        // Assert
        var thrown = await Record.ExceptionAsync(search);
        thrown.Should().BeOfType<SearchProviderException>();
        var failure = (SearchProviderException)thrown!;
        failure.Reason.Should().Be(SearchFailureReason.BadResponse);
        failure.Message.Should().Be(detail);
    }

    [Fact]
    public async Task Given_An_Answer_Past_8_MB_It_Is_A_Bad_Response()
    {
        // Arrange
        var answer = $$"""{"results":[{"content":"{{new string('a', 8 * 1_024 * 1_024)}}"}]}""";
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/search", SiteAnswers.Text(answer, "application/json"));

        // Act
        var search = () => site.SearXng.SearchAsync(ProviderQueries.Of(Searching.Query), Ct);

        // Assert
        var thrown = await Record.ExceptionAsync(search);
        thrown.Should().BeOfType<SearchProviderException>();
        thrown!.Message.Should().Be("answered too much");
    }

    [Theory]
    [InlineData(403, "BadResponse", "answered 403. Its settings.yml needs `json` among `search.formats`")]
    [InlineData(429, "RateLimited", "has reached its rate limit or quota")]
    [InlineData(500, "Unavailable", "answered with the error 500")]
    [InlineData(302, "BadResponse", "answered with the status 302")]
    [InlineData(200, "BadResponse", "answered with something Crawlstone can't read")]
    public async Task Given_A_Broken_Answer_It_Tells_The_Reason(int status, string reason, string detail)
    {
        // Arrange
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/search", SiteAnswers.Html($"<p>{Searching.Text}</p>", status));

        // Act
        var search = () => site.SearXng.SearchAsync(ProviderQueries.Of(Searching.Query), Ct);

        // Assert
        var failure = await Assert.ThrowsAsync<SearchProviderException>(search);
        failure.Reason.ToString().Should().Be(reason);
        failure.Message.Should().Be(detail);
    }

    [Fact]
    public async Task Given_No_Server_It_Is_Unavailable()
    {
        // Arrange
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.SearXngOptions.Change(new() { BaseUrl = $"http://127.0.0.1:{DeadPorts.Next()}" });

        // Act
        var search = () => site.SearXng.SearchAsync(ProviderQueries.Of(Searching.Query), Ct);

        // Assert
        var failure = await Assert.ThrowsAsync<SearchProviderException>(search);
        failure.Reason.Should().Be(SearchFailureReason.Unavailable);
    }
}
