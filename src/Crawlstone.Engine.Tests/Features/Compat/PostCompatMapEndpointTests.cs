using System.Text.Json.Nodes;
using Crawlstone.Engine.Features.Activity;
using Crawlstone.Engine.Features.Compat;
using Crawlstone.Engine.Tests.Features.Activity.Support;
using Crawlstone.Engine.Tests.Features.ApiKeys.Support;
using Crawlstone.Engine.Tests.Features.Mapping.Support;
using Crawlstone.Engine.Tests.Infrastructure.Errors.Support;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Features.Compat;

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
              "data": { "links": ["{{site.Url("/")}}", "{{site.Url("/preise")}}"] }
            }
            """;

        // Act
        var result = await SendAsync($$"""{ "url": "{{site.Url("/")}}", "origin": "js-sdk" }""", 200);

        // Assert
        JsonNode.DeepEquals(Body(result), JsonNode.Parse(expected)).Should().BeTrue(result.ReadAsText());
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
