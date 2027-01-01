using Crawlstone.Engine.Search.Providers;
using Crawlstone.Engine.Search.Requests;
using Crawlstone.Engine.Tests.Search.Support;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Search.Providers;

public class BraveProviderTests : UnitTestBase
{
    private SearchingTestData Searching => Data.Of<SearchingTestData>();

    [Fact]
    public async Task Sends_The_Key_As_A_Header_And_The_Parameters_Of_The_Reference()
    {
        // Arrange
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/brave/web/search", ProviderAnswers.BraveWeb("https://a.test/"));
        var query = ProviderQueries.Of("holz") with
        {
            Count = 50,
            Page = 2,
            TimeRange = new(null, new(2026, 11, 1), new(2026, 11, 20)),
            Country = "at",
            Language = "de-AT"
        };

        // Act
        var result = await site.Brave.SearchAsync(query, Ct);

        // Assert
        result.Hits.Should().ContainSingle();
        site.Loopback.Requests[0].Header("X-Subscription-Token").Should().Be(Searching.Key);
        site.Loopback.Paths[0].Should().Contain("q=holz&count=20&safesearch=moderate&country=AT&search_lang=de");
        site.Loopback.Paths[0].Should().Contain("offset=1&freshness=2026-11-01to2026-11-20&text_decorations=false");
    }

    [Theory]
    [InlineData("zh-TW", "TW", "country=TW&search_lang=zh-hant")]
    [InlineData("zh", "CN", "country=CN&search_lang=zh-hans")]
    [InlineData("pt-BR", "BR", "country=BR&search_lang=pt-br")]
    public async Task Given_A_Language_With_Variants_Brave_Gets_That_Of_The_Country(
        string language, string country, string expected)
    {
        // Arrange
        var query = ProviderQueries.Of(Searching.Query) with
        {
            Country = country,
            Language = language
        };
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/brave/web/search", ProviderAnswers.Json(new { type = "search" }));

        // Act
        await site.Brave.SearchAsync(query, Ct);

        // Assert
        site.Loopback.Paths[0].Should().Contain(expected);
    }

    [Theory]
    [InlineData("CZ", "cs", "Brave does not search by the country `CZ`", 0)]
    [InlineData("AT", "mk", null, 1)]
    [InlineData("AT", "de", null, 0)]
    public async Task Given_A_Country_Or_A_Language_Brave_Does_Not_List_It_Says_So(
        string country, string language, string? problem, int warnings)
    {
        // Arrange
        var query = ProviderQueries.Of(Searching.Query) with
        {
            Country = country,
            Language = language
        };
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/brave/web/search", ProviderAnswers.Json(new { type = "search" }));

        // Act
        var result = await site.Brave.SearchAsync(query, Ct);

        // Assert
        result.CountryProblem.Should().Be(problem);
        result.Warnings.Should().HaveCount(warnings);
    }

    [Fact]
    public async Task Given_Markup_In_A_Hit_Its_Text_Is_Plain()
    {
        // Arrange
        var hit = new { url = "https://a.test/", title = "<strong>List</strong>&lt;T&gt;", description = "a &amp; b" };
        var answer = new { type = "search", web = new { results = new[] { hit } } };
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/brave/web/search", ProviderAnswers.Json(answer));

        // Act
        var result = await site.Brave.SearchAsync(ProviderQueries.Of(Searching.Query), Ct);

        // Assert
        result.Hits.Should().ContainSingle();
        result.Hits[0].Title.Should().Be("List<T>");
        result.Hits[0].Description.Should().Be("a & b");
    }

    [Fact]
    public async Task Reads_News_Hits_With_Their_Date_And_Image()
    {
        // Arrange
        var hit = new
        {
            url = "https://a.test/news",
            title = Searching.Title,
            page_age = "2026-11-18T10:00:00",
            age = "2 days ago",
            thumbnail = new { src = "https://a.test/t.jpg" }
        };

        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer(
            "/brave/news/search", ProviderAnswers.Json(new { type = "news", results = new[] { hit } }));

        // Act
        var result = await site.Brave.SearchAsync(ProviderQueries.Of(Searching.Query, SearchSource.News), Ct);

        // Assert
        result.Hits.Should().ContainSingle();
        result.Hits[0].Date.Should().Be("2026-11-18T10:00:00");
        result.Hits[0].ImageUrl.Should().Be("https://a.test/t.jpg");
    }

    [Fact]
    public async Task Reads_An_Image_Hit_From_Its_Properties()
    {
        // Arrange
        var hit = new { url = "https://a.test/p", properties = new { url = "https://a.test/a.jpg", width = 8 } };
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer(
            "/brave/images/search", ProviderAnswers.Json(new { type = "images", results = new[] { hit } }));

        // Act
        var result = await site.Brave.SearchAsync(ProviderQueries.Of(Searching.Query, SearchSource.Images), Ct);

        // Assert
        result.Hits.Should().ContainSingle();
        result.Hits[0].ImageUrl.Should().Be("https://a.test/a.jpg");
        result.Hits[0].ImageWidth.Should().Be(8);
    }

    [Theory]
    [InlineData(422, "SUBSCRIPTION_TOKEN_INVALID", "Unauthorized")]
    [InlineData(422, "VALIDATION", "BadResponse")]
    [InlineData(429, "RATE_LIMITED", "RateLimited")]
    public async Task Given_An_Error_Its_Code_Tells_The_Reason(int status, string code, string reason)
    {
        // Arrange
        var error = new { type = "ErrorResponse", error = new { code, status, detail = Searching.Text } };
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/brave/web/search", ProviderAnswers.Json(error, status));

        // Act
        var search = () => site.Brave.SearchAsync(ProviderQueries.Of(Searching.Query), Ct);

        // Assert
        var failure = await Assert.ThrowsAsync<SearchProviderException>(search);
        failure.Reason.ToString().Should().Be(reason);
        failure.Message.Should().NotContain(Searching.Text);
    }

    [Fact]
    public async Task Given_A_Redirect_The_Key_Does_Not_Follow_It()
    {
        // Arrange
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/brave/web/search", SiteAnswers.Redirect("/elsewhere"));

        // Act
        var search = () => site.Brave.SearchAsync(ProviderQueries.Of(Searching.Query), Ct);

        // Assert
        await search.Should().ThrowAsync<SearchProviderException>();
        site.Loopback.Requests.Should().ContainSingle();
    }

    [Theory]
    [InlineData("Images", 1, true)]
    [InlineData("Images", 2, false)]
    [InlineData("Web", 10, true)]
    [InlineData("Web", 11, false)]
    public async Task Has_One_Page_Of_Images_And_Ten_Of_The_Rest(string source, int page, bool hasPage)
    {
        // Arrange
        await using var site = await ProviderSite.StartAsync(Searching.Key);

        var query = ProviderQueries.Of(Searching.Query, Enum.Parse<SearchSource>(source)) with
        {
            Page = page
        };

        // Act
        var result = site.Brave.HasPage(query);

        // Assert
        result.Should().Be(hasPage);
    }
}
