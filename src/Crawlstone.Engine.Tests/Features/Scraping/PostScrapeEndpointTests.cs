using System.Text.Json;
using System.Text.Json.Nodes;
using Crawlstone.Engine.Features.Activity;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Tests.Features.Activity.Support;
using Crawlstone.Engine.Tests.Features.ApiKeys.Support;
using Crawlstone.Engine.Tests.Features.Content.Documents.Support;
using Crawlstone.Engine.Tests.Features.Scraping.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.TestHost;

namespace Crawlstone.Engine.Tests.Features.Scraping;

public class PostScrapeEndpointTests(ScrapingFixture fixture) : ScrapingTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Page_That_Never_Comes_The_Record_Has_The_Rungs_That_Were_Tried()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", new HeldVisit().AnswerAsync);

        // Act
        var result = await PostAsync(new { url = site.Url("/"), request = new { timeoutMs = 1_000 } }, 408);
        var record = await Host.WaitForRecordAsync(result.RequestId, Ct);

        // Assert
        record.ErrorCode.Should().Be("timeout");
        record.Fetch!.Attempts.Should().ContainSingle();
        record.Fetch.Attempts[0].Rung.Should().Be(FetchRung.Http);
    }

    [Fact]
    public async Task Returns_The_Page_As_Markdown()
    {
        // Arrange
        var site = Site();

        // Act
        var result = await PostAsync(new { url = site.Url("/") }, 200);

        // Assert
        var page = Body(result);
        page["id"]!.GetValue<string>().Should().Be(result.RequestId.ToString());
        page["markdown"]!.GetValue<string>().Should().Contain(Scraping.Text);
        page["statusCode"]!.GetValue<int>().Should().Be(200);
        page["html"].Should().BeNull();
        page["links"].Should().BeNull();
        page["metadata"]!["title"]!.GetValue<string>().Should().Be(Scraping.Title);
        page["fetch"]!["rung"]!.GetValue<string>().Should().Be("http");
        page["fetch"]!["cache"]!.GetValue<string>().Should().Be("miss");
        page["fetch"]!["attempts"]!.AsArray().Should().ContainSingle();
        page.AsObject().Should().NotContainKey("discoveredLinks");
    }

    [Fact]
    public async Task Given_Every_Format_That_Needs_No_Browser_Each_Is_There()
    {
        // Arrange
        var site = Site();
        var body = new { url = site.Url("/"), formats = new[] { "markdown", "html", "rawHtml", "links", "images" } };

        // Act
        var result = await PostAsync(body, 200);

        // Assert
        var page = Body(result);
        page["rawHtml"]!.GetValue<string>().Should().Be(Scraping.Page);
        page["html"]!.GetValue<string>().Should().Contain(Scraping.Text);
        page["html"]!.GetValue<string>().Should().NotContain("secretScript");
        page["links"]![0]!["url"]!.GetValue<string>().Should().Be(site.Url("/next").AbsoluteUri);
        page["images"]![0]!["url"]!.GetValue<string>().Should().Be(site.Url("/a.png").AbsoluteUri);
    }

    [Theory]
    [InlineData(404)]
    [InlineData(500)]
    public async Task Given_An_Error_Page_Of_The_Site_It_Is_The_Result(int status)
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html(Scraping.Page, status));

        // Act
        var result = await PostAsync(new { url = site.Url("/") }, 200);

        // Assert
        Body(result)["statusCode"]!.GetValue<int>().Should().Be(status);
    }

    [Theory]
    [InlineData("""{ "url": "https://example.org", "fromats": ["html"] }""")]
    [InlineData("""{ "url": "https://example.org", "browser": { "wait": 5 } }""")]
    [InlineData("""{ "url": "https://example.org", "formats": ["pdf"] }""")]
    [InlineData("""{ "url": "https://example.org", "formats": [] }""")]
    [InlineData("""{ "url": "https://example.org", "formats": null }""")]
    [InlineData("""{ "url": "https://example.org", "content": null }""")]
    [InlineData("""{ "url": "https://example.org", "request": { "headers": null } }""")]
    [InlineData("""{ "url": "https://example.org", "request": { "timeoutMs": 1 } }""")]
    [InlineData("""{ "formats": ["html"] }""")]
    [InlineData("""{ "url": null }""")]
    [InlineData("{ ")]
    [InlineData("null")]
    [InlineData("")]
    [InlineData("""{ "url": "https://example.org", "browser": { "waitForSelector": "a\ud800" } }""")]
    [InlineData("""{ "url": "https://example.org", "request": { "headers": { "X-\udc00": "1" } } }""")]
    [InlineData("""{ "url": "https://example.org", "formats": [{ "type": "json", "prompt": "\ud800" }] }""")]
    [InlineData("""{ "url": "https://example.org", "browser": { "actions": [{ "type": "\ud800" }] } }""")]
    public async Task Given_A_Broken_Request_It_Is_Refused_And_Recorded(string body)
    {
        // Arrange
        var key = await IssueKeyAsync();

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Post.Text(body).ToUrl(PostScrapeEndpoint.Route);
            scenario.WithBearer(key.Secret);
            scenario.WithRequestHeader("content-type", "application/json");
            scenario.StatusCodeShouldBe(400);
        });

        var record = await Host.WaitForRecordAsync(result.RequestId, Ct);

        // Assert
        Body(result)["code"]!.GetValue<string>().Should().Be("invalid_request");
        record.ErrorCode.Should().Be("invalid_request");
    }

    [Theory]
    [InlineData("http://127.0.0.1/")]
    [InlineData("http://169.254.169.254/latest/meta-data/")]
    [InlineData("http://[::1]/")]
    [InlineData("file:///etc/passwd")]
    public async Task Given_An_Address_Crawlstone_Never_Visits_It_Is_Refused_And_Recorded(string url)
    {
        // Act
        var result = await PostAsync(new { url }, 400);
        var record = await Host.WaitForRecordAsync(result.RequestId, Ct);

        // Assert
        Body(result)["code"]!.GetValue<string>().Should().Be("blocked_address");
        record.Outcome.Should().Be(RequestOutcome.Failed);
        record.ErrorCode.Should().Be("blocked_address");
    }

    [Fact]
    public async Task Given_A_Page_Limit_A_Pdf_Is_Read_Up_To_It()
    {
        // Arrange
        var pdf = new PdfSources()
            .Line(Scraping.Text, top: 700)
            .Page()
            .Line(Scraping.Changed, top: 700)
            .Build();
        var site = Fixture.Site.NewHost().Answer("/a.pdf", SiteAnswers.Bytes(pdf, "application/pdf"));

        // Act
        var result = await PostAsync(new { url = site.Url("/a.pdf"), documents = new { maxPages = 1 } }, 200);

        // Assert
        var markdown = Body(result)["markdown"]!.GetValue<string>();
        markdown.Should().Contain(Scraping.Text);
        markdown.Should().NotContain(Scraping.Changed);
    }

    [Fact]
    public async Task Given_A_Pdf_That_Is_Not_To_Be_Parsed_The_Answer_Says_So()
    {
        // Arrange
        var pdf = new PdfSources().Line(Scraping.Text, top: 700).Build();
        var site = Fixture.Site.NewHost().Answer("/a.pdf", SiteAnswers.Bytes(pdf, "application/pdf"));

        // Act
        var result = await PostAsync(new { url = site.Url("/a.pdf"), documents = new { parse = false } }, 422);

        // Assert
        Body(result)["code"]!.GetValue<string>().Should().Be("unprocessable");
    }

    [Fact]
    public async Task Given_No_Key_The_Site_Is_Not_Visited()
    {
        // Arrange
        var site = Site();

        // Act
        await Host.Scenario(scenario =>
        {
            scenario.Post.Json(new { url = site.Url("/") }).ToUrl(PostScrapeEndpoint.Route);
            scenario.StatusCodeShouldBe(401);
        });

        // Assert
        site.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Records_What_Was_Asked_For_Without_Its_Secrets()
    {
        // Arrange
        var site = Site();
        var body = new
        {
            url = $"{site.Url("/")}?token={Scraping.Secret}&page=2",
            request = new { headers = new Dictionary<string, string> { ["Cookie"] = Scraping.Secret } }
        };

        // Act
        var result = await PostAsync(body, 200);
        var record = await Host.WaitForRecordAsync(result.RequestId, Ct);

        // Assert
        JsonSerializer.Serialize(record).Should().NotContain(Scraping.Secret);
        record.Options.Should().Contain("Cookie");
        record.Target.Should().EndWith("&page=2");
        record.Host.Should().Be(site.Name);
        record.Kind.Should().Be(RequestKind.Scrape);
        record.Outcome.Should().Be(RequestOutcome.Succeeded);
        record.Fetch!.StatusCode.Should().Be(200);
        record.Fetch.Cache.Should().Be("bypass");
        record.Fetch.Attempts.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Caller_That_Leaves_The_Fetch_Stops_And_The_Record_Says_Cancelled()
    {
        // Arrange
        var key = await IssueKeyAsync();
        var visit = new HeldVisit();
        var site = Fixture.Site.NewHost().Answer("/", visit.AnswerAsync);
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        using var client = Host.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", key.Secret.Reveal());

        // Act
        var call = client.PostAsJsonAsync(PostScrapeEndpoint.Route, new { url = site.Url("/") }, leaving.Token);
        await visit.Arrived.WaitAsync(Ct);
        await leaving.CancelAsync();
        await Record.ExceptionAsync(() => call);

        // Assert
        await visit.Left.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);
        var record = await Host.WaitForRecordOfHostAsync(site.Name, Ct);
        record.Outcome.Should().Be(RequestOutcome.Cancelled);
    }

    private async Task<IScenarioResult> PostAsync(object body, int status)
    {
        var key = await IssueKeyAsync();

        return await Host.Scenario(scenario =>
        {
            scenario.Post.Json(body).ToUrl(PostScrapeEndpoint.Route);
            scenario.WithBearer(key.Secret);
            scenario.StatusCodeShouldBe(status);
        });
    }

    private static JsonNode Body(IScenarioResult result) => JsonNode.Parse(result.ReadAsText())!;
}
