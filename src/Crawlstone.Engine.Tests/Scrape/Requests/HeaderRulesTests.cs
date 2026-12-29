using System.Text.Json;
using Crawlstone.Engine.ApiKeys.Secrets;
using Crawlstone.Engine.Firecrawl.Endpoints;
using Crawlstone.Engine.Jobs.Endpoints;
using Crawlstone.Engine.Scrape.Endpoints;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Search.Endpoints;
using Crawlstone.Engine.Tests.Activity.Support;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Scrape.Support;

namespace Crawlstone.Engine.Tests.Scrape.Requests;

public class HeaderRulesTests(ScrapingFixture fixture) : ScrapingTestBase(fixture)
{
    private const string Options = """{ "headers": HEADERS }""";

    // Every way for a caller's headers into Crawlstone
    public static TheoryData<string, string> Endpoints =>
        new()
        {
            { PostScrapeEndpoint.Route, $$"""{ "url": "https://a.test", "request": {{Options}} }""" },
            { PostBatchEndpoint.Route, $$"""{ "urls": ["https://a.test"], "scrape": { "request": {{Options}} } }""" },
            { PostCrawlEndpoint.Route, $$"""{ "url": "https://a.test", "scrape": { "request": {{Options}} } }""" },
            { PostSearchEndpoint.Route, $$"""{ "query": "a", "scrape": { "request": {{Options}} } }""" },
            { PostCompatScrapeEndpoint.Route, """{ "url": "https://a.test", "headers": HEADERS }""" },
            { PostCompatBatchEndpoint.Route, """{ "urls": ["https://a.test"], "headers": HEADERS }""" },
            { PostCompatCrawlEndpoint.Route, $$"""{ "url": "https://a.test", "scrapeOptions": {{Options}} }""" },
            {
                PostCompatSearchEndpoint.Route,
                """{ "query": "a", "scrapeOptions": { "formats": ["markdown"], "headers": HEADERS } }"""
            }
        };

    [Theory]
    [InlineData("X-Käse", "`X-K`")]
    [InlineData("X Y", "`X`")]
    [InlineData("Authorization: Bearer geheim", "`Authorization`")]
    [InlineData("Authorization=geheim", "`Authorization`")]
    [InlineData("Authorization;geheim", "`Authorization`")]
    [InlineData("Authorization,geheim", "`Authorization`")]
    [InlineData("Authorization\"geheim", "`Authorization`")]
    [InlineData("Authorization/geheim", "`Authorization`")]
    [InlineData("Authorization\u00a0geheim", "`Authorization`")]
    [InlineData("Authorization：geheim", "`Authorization`")]
    [InlineData("Authorization\0geheim", "`Authorization`")]
    [InlineData(": geheim", "A header needs a name")]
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

    [Fact]
    public void Given_A_Header_In_Two_Spellings_It_Is_Told_That_It_Is_There_Twice()
    {
        // Arrange
        var headers = new Dictionary<string, string>
        {
            ["Cookie"] = "a=1",
            ["cookie"] = "b=2"
        };

        // Act
        var problem = HeaderRules.ProblemOf(headers);

        // Assert
        problem.Should().Be("The header `Cookie` is there twice.");
    }

    [Theory]
    [MemberData(nameof(Endpoints))]
    public async Task Given_A_Header_That_Is_Not_Ascii_Each_Endpoint_Answers_400_And_Names_It(string route, string body)
    {
        // Arrange
        var key = await IssueKeyAsync();
        var ofValue = body.Replace("HEADERS", $$"""{ "X-Caller": "{{Scraping.Secret}} ü" }""");
        var ofName = body.Replace("HEADERS", $$"""{ "X-Käse": "{{Scraping.Secret}}" }""");

        // Act
        var value = (await PostAsync(route, ofValue, key.Secret)).ReadAsText();
        var name = (await PostAsync(route, ofName, key.Secret)).ReadAsText();

        // Assert
        name.Should().Contain("X-K");
        value.Should().Contain("X-Caller");
        name.Should().NotContain(Scraping.Secret);
        value.Should().NotContain(Scraping.Secret);
    }

    [Theory]
    [MemberData(nameof(Endpoints))]
    public async Task Given_Lines_In_The_Place_Of_Names_The_Request_Log_Keeps_No_Value(string route, string body)
    {
        // Arrange
        var key = await IssueKeyAsync();
        var line = $"Authorization: Bearer {Scraping.Secret}";
        var lines = body.Replace("HEADERS", $$"""{ "{{line}}": "", "Authorization: {{Scraping.Secret}}": "" }""");

        // Act
        var refused = await PostAsync(route, lines, key.Secret);
        var record = await Host.WaitForRecordAsync(refused.RequestId, Ct);

        // Assert
        record.ErrorMessage.Should().Contain("Authorization");
        JsonSerializer.Serialize(record).Should().NotContain(Scraping.Secret);
    }

    private static string? ProblemOf(string name, string value) =>
        HeaderRules.ProblemOf(new Dictionary<string, string>
        {
            [name] = value
        });

    private Task<IScenarioResult> PostAsync(string route, string body, ApiKeySecret key) =>
        Host.Scenario(scenario =>
        {
            scenario.Post.Text(body).ToUrl(route);
            scenario.WithBearer(key);
            scenario.WithRequestHeader("content-type", "application/json");
            scenario.StatusCodeShouldBe(400);
        });
}
