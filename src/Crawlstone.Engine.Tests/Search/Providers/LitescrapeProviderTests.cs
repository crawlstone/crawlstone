using Crawlstone.Engine.Search.Providers;
using Crawlstone.Engine.Search.Requests;
using Crawlstone.Engine.Tests.Search.Support;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Search.Providers;

public class LitescrapeProviderTests : UnitTestBase
{
    private SearchingTestData Searching => Data.Of<SearchingTestData>();

    private static ProviderQuery QueryAtLocation() =>
        ProviderQueries.Of("holz") with
        {
            Country = "AT",
            Location = "Vienna,Austria"
        };

    [Fact]
    public async Task Posts_The_Query_With_The_Key_And_Reads_The_Organic_Hits()
    {
        // Arrange
        var sent = "";
        var organic = new[] { new { link = "https://a.test/", title = Searching.Title, snippet = Searching.Text } };
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/litescrape/search", async context =>
        {
            sent = await new StreamReader(context.Request.Body).ReadToEndAsync(Ct);
            await ProviderAnswers.Json(new { search_parameters = new { }, organic_results = organic })(context);
        });

        var query = ProviderQueries.Of("holz") with
        {
            TimeRange = new(TimeRangePreset.Month),
            Country = "AT"
        };

        // Act
        var result = await site.Litescrape.SearchAsync(query, Ct);

        // Assert
        result.Hits.Should().ContainSingle();
        result.Hits[0].Description.Should().Be(Searching.Text);
        site.Loopback.Requests[0].Header("Authorization").Should().Be($"Bearer {Searching.Key}");
        sent.Should().Be(
            """{"q":"holz","num":10,"start":0,"gl":"at","tbs":"qdr:m","fast_mode":true}""");
    }

    [Fact]
    public async Task Given_A_Location_It_Is_Sent_Beside_The_Country()
    {
        // Arrange
        var sent = "";
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/litescrape/search", async context =>
        {
            sent = await new StreamReader(context.Request.Body).ReadToEndAsync(Ct);
            await ProviderAnswers.Json(new { search_parameters = new { } })(context);
        });

        // Act
        var result = await site.Litescrape.SearchAsync(QueryAtLocation(), Ct);

        // Assert
        result.SearchedAtLocation.Should().BeTrue();
        sent.Should().Be(
            """{"q":"holz","num":10,"start":0,"gl":"at","location":"Vienna,Austria","fast_mode":true}""");
    }

    [Fact]
    public async Task Given_A_Location_Litescrape_Refuses_The_Country_Still_Finds()
    {
        // Arrange
        var organic = new[] { new { link = "https://a.test/", title = Searching.Title } };
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/litescrape/search", async context =>
        {
            var sent = await new StreamReader(context.Request.Body).ReadToEndAsync(Ct);
            var isRefused = sent.Contains("location");
            var answer = new { search_parameters = new { }, organic_results = organic };
            await ProviderAnswers.Json(answer, isRefused ? 400 : 200)(context);
        });

        // Act
        var result = await site.Litescrape.SearchAsync(QueryAtLocation(), Ct);

        // Assert
        result.Hits.Should().ContainSingle();
        result.SearchedAtLocation.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Further_Page_Litescrape_Refuses_It_Is_Not_Asked_Again()
    {
        // Arrange
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/litescrape/search", ProviderAnswers.Json(new { }, 400));

        // Act
        var search = () => site.Litescrape.SearchAsync(QueryAtLocation() with { Page = 2 }, Ct);

        // Assert
        await search.Should().ThrowAsync<SearchProviderException>();
        site.Loopback.Requests.Should().ContainSingle();
    }

    [Theory]
    [InlineData("nb", "no")]
    [InlineData("zh", "zh-cn")]
    [InlineData("pt-BR", "pt-br")]
    [InlineData("de", "de")]
    public async Task Given_A_Language_It_Is_Sent_Under_The_Code_Of_Google(string language, string expected)
    {
        // Arrange
        var sent = "";
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/litescrape/search", async context =>
        {
            sent = await new StreamReader(context.Request.Body).ReadToEndAsync(Ct);
            await ProviderAnswers.Json(new { search_parameters = new { } })(context);
        });

        var query = ProviderQueries.Of(Searching.Query) with
        {
            Language = language
        };

        // Act
        await site.Litescrape.SearchAsync(query, Ct);

        // Assert
        sent.Should().Contain($"\"hl\":\"{expected}\"");
    }

    [Fact]
    public async Task Given_Markup_In_A_Hit_Its_Text_Is_Plain()
    {
        // Arrange
        var organic = new[] { new { link = "https://a.test/", title = "<b>List</b><T>", snippet = "a &amp; b" } };
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer(
            "/litescrape/search", ProviderAnswers.Json(new { search_parameters = new { }, organic_results = organic }));

        // Act
        var result = await site.Litescrape.SearchAsync(ProviderQueries.Of(Searching.Query), Ct);

        // Assert
        result.Hits.Should().ContainSingle();
        result.Hits[0].Title.Should().Be("List<T>");
        result.Hits[0].Description.Should().Be("a & b");
    }

    [Fact]
    public async Task Given_News_It_Asks_For_Them_And_Reads_Their_Dates()
    {
        // Arrange
        var sent = "";
        var news = new[] { new { link = "https://a.test/", title = Searching.Title, date = "2 hours ago" } };
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/litescrape/search", async context =>
        {
            sent = await new StreamReader(context.Request.Body).ReadToEndAsync(Ct);
            await ProviderAnswers.Json(new { search_parameters = new { }, news_results = news })(context);
        });

        // Act
        var result = await site.Litescrape.SearchAsync(
            ProviderQueries.Of(Searching.Query, SearchSource.News) with { Page = 3 }, Ct);

        // Assert
        result.Hits.Should().ContainSingle();
        result.Hits[0].Date.Should().Be("2 hours ago");
        sent.Should().Contain("\"start\":20");
        sent.Should().Contain("\"tbm\":\"nws\"");
    }

    [Fact]
    public async Task Given_Images_They_Have_Their_Own_Endpoint_And_Larger_Pages()
    {
        // Arrange
        var sent = "";
        var images = new[]
        {
            new
            {
                link = "https://a.test/", original = "https://a.test/a.jpg", original_width = 640, original_height = 480
            }
        };
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/litescrape/images", async context =>
        {
            sent = await new StreamReader(context.Request.Body).ReadToEndAsync(Ct);
            await ProviderAnswers.Json(new { search_parameters = new { }, images_results = images })(context);
        });

        var query = ProviderQueries.Of("holz", SearchSource.Images) with
        {
            Count = 50,
            Page = 2
        };

        // Act
        var result = await site.Litescrape.SearchAsync(query, Ct);

        // Assert
        result.Hits.Should().ContainSingle();
        result.Hits[0].ImageUrl.Should().Be("https://a.test/a.jpg");
        result.Hits[0].ImageWidth.Should().Be(640);
        result.Hits[0].ImageHeight.Should().Be(480);
        sent.Should().Be("""{"q":"holz","num":50,"start":50}""");
    }

    [Fact]
    public async Task Given_Refused_Images_At_A_Location_They_Are_Asked_Once()
    {
        // Arrange
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/litescrape/images", ProviderAnswers.Json(new { }, 400));

        // Act
        var search = () => site.Litescrape.SearchAsync(QueryAtLocation() with { Source = SearchSource.Images }, Ct);

        // Assert
        await search.Should().ThrowAsync<SearchProviderException>();
        site.Loopback.Requests.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Hit_Behind_A_Redirect_Of_Google_It_Has_No_Address()
    {
        // Arrange
        var organic = new[] { new { link = "https://www.google.com/goto?url=x" }, new { link = "https://a.test/" } };
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer(
            "/litescrape/search", ProviderAnswers.Json(new { search_parameters = new { }, organic_results = organic }));

        // Act
        var result = await site.Litescrape.SearchAsync(ProviderQueries.Of(Searching.Query), Ct);

        // Assert
        result.Hits.Select(hit => hit.Url).Should().Equal(null, "https://a.test/");
    }

    [Fact]
    public async Task Given_Only_Redirects_Of_Google_It_Is_No_Answer()
    {
        // Arrange
        var organic = new[] { new { link = "https://www.google.com/goto?url=x" } };
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer(
            "/litescrape/search", ProviderAnswers.Json(new { search_parameters = new { }, organic_results = organic }));

        // Act
        var search = () => site.Litescrape.SearchAsync(ProviderQueries.Of(Searching.Query), Ct);

        // Assert
        var failure = await Assert.ThrowsAsync<SearchProviderException>(search);
        failure.Reason.Should().Be(SearchFailureReason.BadResponse);
    }

    [Fact]
    public async Task Given_A_Refused_Key_It_Is_Unauthorized()
    {
        // Arrange
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/litescrape/search", SiteAnswers.Status(401));

        // Act
        var search = () => site.Litescrape.SearchAsync(ProviderQueries.Of(Searching.Query), Ct);

        // Assert
        var failure = await Assert.ThrowsAsync<SearchProviderException>(search);
        failure.Reason.Should().Be(SearchFailureReason.Unauthorized);
    }
}
