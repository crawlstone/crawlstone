using Flint.Features.ApiKeys;
using Flint.Features.Compat;
using Flint.Features.Jobs;
using Flint.Features.Scraping;
using Flint.Features.Scraping.Requests;
using Flint.Features.Searching;
using Flint.Tests.Features.ApiKeys.Support;
using Flint.Tests.Features.Scraping.Support;

namespace Flint.Tests.Features.Scraping.Requests;

public class HeaderRulesTests(ScrapingFixture fixture) : ScrapingTestBase(fixture)
{
    private const string Options = """{ "headers": HEADERS }""";

    [Theory]
    [InlineData("X-Käse", "`X-Käse`")]
    [InlineData("X Y", "`X`")]
    [InlineData("Authorization: Bearer geheim", "`Authorization`")]
    [InlineData("", "A header needs a name")]
    public void Given_A_Name_That_Is_None_It_Is_Told_Without_What_Follows_It(string name, string told)
    {
        // Act
        var problem = ProblemOf(name, "1");

        // Assert
        problem.Should().Contain(told);
        problem.Should().NotContain("geheim");
    }

    [Theory]
    [InlineData("geheim ü")]
    [InlineData("geheim\r\nHost: b")]
    [InlineData(null)]
    public void Given_A_Value_No_Header_Can_Have_Its_Name_Is_Told_And_Not_The_Value(string? value)
    {
        // Act
        var problem = ProblemOf("X-Caller", value!);

        // Assert
        problem.Should().Contain("`X-Caller`");
        problem.Should().NotContain("geheim");
    }

    [Theory]
    [InlineData(PostScrapeEndpoint.Route, $$"""{ "url": "https://a.test", "request": {{Options}} }""")]
    [InlineData(PostBatchEndpoint.Route, $$"""{ "urls": ["https://a.test"], "scrape": { "request": {{Options}} } }""")]
    [InlineData(PostCrawlEndpoint.Route, $$"""{ "url": "https://a.test", "scrape": { "request": {{Options}} } }""")]
    [InlineData(PostSearchEndpoint.Route, $$"""{ "query": "a", "scrape": { "request": {{Options}} } }""")]
    [InlineData(PostCompatScrapeEndpoint.Route, """{ "url": "https://a.test", "headers": HEADERS }""")]
    [InlineData(PostCompatBatchEndpoint.Route, """{ "urls": ["https://a.test"], "headers": HEADERS }""")]
    [InlineData(PostCompatCrawlEndpoint.Route, $$"""{ "url": "https://a.test", "scrapeOptions": {{Options}} }""")]
    [InlineData(
        PostCompatSearchEndpoint.Route,
        """{ "query": "a", "scrapeOptions": { "formats": ["markdown"], "headers": HEADERS } }""")]
    public async Task Given_A_Header_That_Is_Not_Ascii_Each_Endpoint_Answers_400_And_Names_It(string route, string body)
    {
        // Arrange
        var key = await IssueKeyAsync();
        var ofValue = body.Replace("HEADERS", $$"""{ "X-Caller": "{{Scraping.Secret}} ü" }""");
        var ofName = body.Replace("HEADERS", $$"""{ "X-Käse": "{{Scraping.Secret}}" }""");

        // Act
        var value = await PostAsync(route, ofValue, key.Secret);
        var name = await PostAsync(route, ofName, key.Secret);

        // Assert
        name.Should().Contain("X-K");
        value.Should().Contain("X-Caller");
        name.Should().NotContain(Scraping.Secret);
        value.Should().NotContain(Scraping.Secret);
    }

    private static string? ProblemOf(string name, string value) =>
        HeaderRules.ProblemOf(new Dictionary<string, string>
        {
            [name] = value
        });

    private async Task<string> PostAsync(string route, string body, ApiKeySecret key)
    {
        var result = await Host.Scenario(scenario =>
        {
            scenario.Post.Text(body).ToUrl(route);
            scenario.WithBearer(key);
            scenario.WithRequestHeader("content-type", "application/json");
            scenario.StatusCodeShouldBe(400);
        });

        return result.ReadAsText();
    }
}
