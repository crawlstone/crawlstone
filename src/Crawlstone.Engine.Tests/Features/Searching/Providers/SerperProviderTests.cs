using Crawlstone.Engine.Features.Searching;
using Crawlstone.Engine.Features.Searching.Providers;
using Crawlstone.Engine.Tests.Features.Searching.Support;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Features.Searching.Providers;

public class SerperProviderTests : UnitTestBase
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
        site.Loopback.Answer("/serper/search", async context =>
        {
            sent = await new StreamReader(context.Request.Body).ReadToEndAsync(Ct);
            await ProviderAnswers.Json(new { searchParameters = new { }, organic })(context);
        });

        var query = ProviderQueries.Of("holz") with
        {
            TimeRange = new(TimeRangePreset.Month),
            Country = "AT"
        };

        // Act
        var result = await site.Serper.SearchAsync(query, Ct);

        // Assert
        result.Hits.Should().ContainSingle();
        result.Hits[0].Description.Should().Be(Searching.Text);
        site.Loopback.Requests[0].Header("X-API-KEY").Should().Be(Searching.Key);
        sent.Should().Be("""{"q":"holz","num":10,"page":1,"gl":"at","tbs":"qdr:m"}""");
    }

    [Fact]
    public async Task Given_A_Location_It_Is_Sent_Beside_The_Country()
    {
        // Arrange
        var sent = "";
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/serper/search", async context =>
        {
            sent = await new StreamReader(context.Request.Body).ReadToEndAsync(Ct);
            await ProviderAnswers.Json(new { searchParameters = new { } })(context);
        });

        // Act
        var result = await site.Serper.SearchAsync(QueryAtLocation(), Ct);

        // Assert
        result.SearchedAtLocation.Should().BeTrue();
        sent.Should().Be("{\"q\":\"holz\",\"num\":10,\"page\":1,\"gl\":\"at\",\"location\":\"Vienna,Austria\"}");
    }

    [Fact]
    public async Task Given_A_Location_Serper_Refuses_The_Country_Still_Finds()
    {
        // Arrange
        var organic = new[] { new { link = "https://a.test/", title = Searching.Title } };
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/serper/search", async context =>
        {
            var sent = await new StreamReader(context.Request.Body).ReadToEndAsync(Ct);
            var isRefused = sent.Contains("location");
            await ProviderAnswers.Json(new { searchParameters = new { }, organic }, isRefused ? 400 : 200)(context);
        });

        // Act
        var result = await site.Serper.SearchAsync(QueryAtLocation(), Ct);

        // Assert
        result.Hits.Should().ContainSingle();
        result.SearchedAtLocation.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Further_Page_Serper_Refuses_It_Is_Not_Asked_Again()
    {
        // Arrange
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/serper/search", ProviderAnswers.Json(new { }, 400));

        // Act
        var search = () => site.Serper.SearchAsync(QueryAtLocation() with { Page = 2 }, Ct);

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
        site.Loopback.Answer("/serper/search", async context =>
        {
            sent = await new StreamReader(context.Request.Body).ReadToEndAsync(Ct);
            await ProviderAnswers.Json(new { searchParameters = new { } })(context);
        });

        var query = ProviderQueries.Of(Searching.Query) with
        {
            Language = language
        };

        // Act
        await site.Serper.SearchAsync(query, Ct);

        // Assert
        sent.Should().Contain($"\"hl\":\"{expected}\"");
    }

    [Fact]
    public async Task Given_Markup_In_A_Hit_Its_Text_Is_Plain()
    {
        // Arrange
        var organic = new[] { new { link = "https://a.test/", title = "<b>List</b><T>", snippet = "a &amp; b" } };
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/serper/search", ProviderAnswers.Json(new { searchParameters = new { }, organic }));

        // Act
        var result = await site.Serper.SearchAsync(ProviderQueries.Of(Searching.Query), Ct);

        // Assert
        result.Hits.Should().ContainSingle();
        result.Hits[0].Title.Should().Be("List<T>");
        result.Hits[0].Description.Should().Be("a & b");
    }

    [Theory]
    [InlineData("News", "/serper/news", "news")]
    [InlineData("Images", "/serper/images", "images")]
    public async Task Given_Another_Source_It_Has_Its_Own_Endpoint(string source, string path, string property)
    {
        // Arrange
        var answer = new Dictionary<string, object>
        {
            ["searchParameters"] = new { },
            [property] = new[] { new { link = "https://a.test/", imageUrl = "https://a.test/a.jpg" } }
        };

        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer(path, ProviderAnswers.Json(answer));

        // Act
        var result = await site.Serper.SearchAsync(
            ProviderQueries.Of(Searching.Query, Enum.Parse<SearchSource>(source)), Ct);

        // Assert
        result.Hits.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Refused_Key_It_Is_Unauthorized()
    {
        // Arrange
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/serper/search", SiteAnswers.Status(403));

        // Act
        var search = () => site.Serper.SearchAsync(ProviderQueries.Of(Searching.Query), Ct);

        // Assert
        var failure = await Assert.ThrowsAsync<SearchProviderException>(search);
        failure.Reason.Should().Be(SearchFailureReason.Unauthorized);
    }
}
