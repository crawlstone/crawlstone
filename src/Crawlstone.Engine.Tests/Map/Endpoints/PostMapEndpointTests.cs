using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Map.Endpoints;
using Crawlstone.Engine.Tests.Activity.Support;
using Crawlstone.Engine.Tests.Map.Support;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Map.Endpoints;

public class PostMapEndpointTests(MappingFixture fixture) : MappingTestBase(fixture)
{
    [Fact]
    public async Task Returns_The_Links_And_Records_One_Map()
    {
        // Arrange
        var host = Fixture.Site.NewHost();
        host.Answer("/", SiteAnswers.Html(
            $"<title>{Mapping.Title}</title><meta name=description content='{Mapping.Description}'><a href=/a>Zirbe</a>"));

        // Act
        var result = await PostAsync($$"""{ "url": "{{host.Url($"/?token={Mapping.Secret}")}}" }""", 200);
        var record = await Host.WaitForRecordAsync(result.RequestId, Ct);

        // Assert
        var links = Body(result)["links"]!.AsArray();
        links.Should().HaveCount(2);
        links[0]!["url"]!.GetValue<string>().Should().Be(host.Url("/").AbsoluteUri);
        links[0]!["title"]!.GetValue<string>().Should().Be(Mapping.Title);
        links[0]!["description"]!.GetValue<string>().Should().Be(Mapping.Description);
        links[1]!["title"]!.GetValue<string>().Should().Be("Zirbe");
        Body(result)["warnings"]!.AsArray().Should().BeEmpty();

        record.Kind.Should().Be(RequestKind.Map);
        record.Host.Should().Be(host.Name);
        record.Outcome.Should().Be(RequestOutcome.Succeeded);
        record.Options.Should().Contain("\"limit\"");
        $"{record}".Should().NotContain(Mapping.Secret);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("""{ "limit": 5 }""")]
    [InlineData("""{ "url": "/path" }""")]
    [InlineData("""{ "url": "https://a.test/", "limit": 0 }""")]
    [InlineData("""{ "url": "https://a.test/", "limit": 100001 }""")]
    [InlineData("""{ "url": "https://a.test/", "timeoutMs": 1 }""")]
    [InlineData("""{ "url": "https://a.test/", "sitemap": "all" }""")]
    [InlineData("""{ "url": "https://a.test/", "maxDepth": 2 }""")]
    [InlineData("""{ "url": "https://anna:geheim@a.test/" }""")]
    [InlineData("""{ "url": "https://\u0378.test/" }""")]
    public async Task Given_A_Broken_Request_It_Is_Refused(string request)
    {
        // Act
        var result = await PostAsync(request, 400);

        // Assert
        Body(result)["code"]!.GetValue<string>().Should().Be("invalid_request");
    }

    [Fact]
    public async Task Given_No_Key_It_Is_Unauthorized()
    {
        // Act & Assert
        await Host.Scenario(scenario =>
        {
            scenario.Post.Text("{}").ToUrl(PostMapEndpoint.Route);
            scenario.WithRequestHeader("content-type", "application/json");
            scenario.StatusCodeShouldBe(401);
        });
    }

    [Theory]
    [InlineData("http://127.0.0.1/")]
    [InlineData("http://169.254.169.254/latest/meta-data/")]
    [InlineData("ftp://a.test/")]
    public async Task Given_An_Address_Nobody_May_Reach_It_Is_Blocked(string url)
    {
        // Act
        var result = await PostAsync($$"""{ "url": "{{url}}" }""", 400);

        // Assert
        Body(result)["code"]!.GetValue<string>().Should().Be("blocked_address");
    }
}
