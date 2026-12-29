using System.Text.Json.Nodes;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Firecrawl.Endpoints;
using Crawlstone.Engine.Tests.Activity.Support;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Infrastructure.Errors.Support;
using Crawlstone.Engine.Tests.Map.Support;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Firecrawl.Endpoints;

public class PostCompatMapEndpointTests(MappingFixture fixture) : MappingTestBase(fixture)
{
    [Fact]
    public async Task Answers_The_Links_For_Every_Release_Of_The_Sdk()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html("<a href='/preise'>Preise</a>"));
        var expected = $$"""
            {
              "success": true,
              "links": [{ "url": "{{site.Url("/")}}" }, { "url": "{{site.Url("/preise")}}", "title": "Preise" }],
              "data": { "links": ["{{site.Url("/")}}", "{{site.Url("/preise")}}"] },
              "sitemapFound": false
            }
            """;

        // Act
        var result = await SendAsync($$"""{ "url": "{{site.Url("/")}}", "origin": "js-sdk" }""", 200);

        // Assert
        var body = Body(result).AsObject();
        body.Remove("id", out var id);
        id!.GetValue<Guid>().Should().Be(result.RequestId);
        JsonNode.DeepEquals(body, JsonNode.Parse(expected)).Should().BeTrue(result.ReadAsText());
    }

    [Theory]
    [InlineData("include", "/a", true)]
    [InlineData("include", "https://elsewhere.test/a", true)]
    [InlineData("include", null, false)]
    [InlineData("skip", "/a", null)]
    public async Task Says_Whether_A_Sitemap_Lists_An_Address(string sitemap, string? listed, bool? found)
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html("<a href='/b'>B</a>"));
        if (listed is not null) site.Answer("/sitemap.xml", SitemapAnswers.Of(new Uri(site.Url("/"), listed)));

        // Act
        var result = await SendAsync($$"""{ "url": "{{site.Url("/")}}", "sitemap": "{{sitemap}}" }""", 200);

        // Assert
        (Body(result)["sitemapFound"]?.GetValue<bool>()).Should().Be(found);
    }

    [Theory]
    [InlineData("""{ }""", "url")]
    [InlineData("""{ "url": "https://a.test", "limit": 0 }""", "limit")]
    [InlineData("""{ "url": "https://a.test", "timeout": 1 }""", "timeout")]
    [InlineData("""{ "url": "https://a.test", "sitemap": "maybe" }""", "sitemap")]
    public async Task Given_What_Crawlstone_Cannot_Take_The_Refusal_Names_The_Callers_Field(string body, string field)
    {
        // Act
        var result = await SendAsync(body, 400);

        // Assert
        result.Assert.CompatRefusal(field);
    }

    [Fact]
    public async Task Given_An_Ignored_Option_And_A_Limit_Both_Are_Warned_Of_And_Recorded()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html("<a href='/a'>A</a><a href='/b'>B</a>"));

        // Act
        var result = await SendAsync($$"""{ "url": "{{site.Url("/")}}", "limit": 1, "location": { } }""", 200);
        var record = await Host.WaitForRecordAsync(result.RequestId, Ct);

        // Assert
        record.Kind.Should().Be(RequestKind.Map);
        record.Target.Should().Be(site.Url("/").AbsoluteUri);
        record.Warnings.Should().HaveCount(2);
        Body(result)["warning"]!.GetValue<string>().Should().Contain("`location`");
        Body(result)["links"]!.AsArray().Should().ContainSingle();
        Body(result)["warning"]!.GetValue<string>().Should().Contain("limit of 1");
    }

    [Fact]
    public async Task Given_A_Refused_Map_It_Is_Recorded_As_Failed()
    {
        // Act
        var result = await SendAsync("""{ "url": "a.test", "limit": 0 }""", 400);
        var record = await Host.WaitForRecordAsync(result.RequestId, Ct);

        // Assert
        record.Kind.Should().Be(RequestKind.Map);
        record.Host.Should().Be("a.test");
        record.Outcome.Should().Be(RequestOutcome.Failed);
    }

    private async Task<IScenarioResult> SendAsync(string body, int status)
    {
        var key = await IssueKeyAsync();

        return await Host.Scenario(scenario =>
        {
            scenario.Post.Text(body).ToUrl(PostCompatMapEndpoint.Route);
            scenario.WithBearer(key.Secret);
            scenario.StatusCodeShouldBe(status);
        });
    }
}
