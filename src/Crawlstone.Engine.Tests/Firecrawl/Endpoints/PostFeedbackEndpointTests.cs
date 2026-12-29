using Crawlstone.Engine.Firecrawl.Endpoints;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Firecrawl.Support;
using Crawlstone.Engine.Tests.Scrape.Support;

namespace Crawlstone.Engine.Tests.Firecrawl.Endpoints;

public class PostFeedbackEndpointTests(ScrapingFixture fixture) : CompatTestBase(fixture)
{
    [Theory]
    [InlineData(PostFeedbackEndpoint.Route)]
    [InlineData("/v2/search/0197f0a0-0000-7000-8000-000000000000/feedback")]
    public async Task Given_Feedback_It_Is_Dropped_And_The_Answer_Says_So(string url)
    {
        // Arrange
        var key = await IssueKeyAsync();

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Post.Text("""{ "rating": "good" }""").ToUrl(url);
            scenario.WithBearer(key.Secret);
            scenario.StatusCodeShouldBe(200);
        });

        // Assert
        var body = Body(result);
        body["success"]!.GetValue<bool>().Should().BeTrue();
        body["feedbackId"]!.GetValue<Guid>().Should().NotBeEmpty();
        body["creditsRefunded"]!.GetValue<int>().Should().Be(0);
        body["warning"]!.GetValue<string>().Should().Contain("dropped");
    }
}
