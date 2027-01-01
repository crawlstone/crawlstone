using System.Text.Json;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Search.Endpoints;
using Crawlstone.Engine.Tests.Activity.Support;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Search.Support;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Search.Endpoints;

public class PostSearchEndpointTests(SearchingFixture fixture) : SearchingTestBase(fixture)
{
    [Fact]
    public async Task Returns_The_Web_Hits_With_Their_Positions()
    {
        // Arrange
        Fixture.SearXngAnswers(Searching.Query, ProviderAnswers.SearXng(
            ProviderAnswers.SearXngHit("https://a.test/1", $"List<T> {Searching.Title}", Searching.Text),
            ProviderAnswers.SearXngHit("https://a.test/2")));

        // Act
        var result = await PostAsync(new { query = Searching.Query }, 200);

        // Assert
        var body = Body(result);
        body["provider"]!.GetValue<string>().Should().Be("searxng");
        body["web"]!.AsArray().Should().HaveCount(2);
        body["web"]![0]!["position"]!.GetValue<int>().Should().Be(1);
        body["web"]![0]!["title"]!.GetValue<string>().Should().Be($"List<T> {Searching.Title}");
        body["web"]![0]!["description"]!.GetValue<string>().Should().Be(Searching.Text);
        body["web"]![1]!["position"]!.GetValue<int>().Should().Be(2);
        body["news"]!.AsArray().Should().BeEmpty();
        body["images"]!.AsArray().Should().BeEmpty();
    }

    [Fact]
    public async Task Returns_News_And_Images_When_Asked()
    {
        // Arrange
        var hit = new { url = "https://a.test/n", img_src = "https://a.test/a.jpg", publishedDate = "2026-11-01" };
        Fixture.SearXngAnswers(Searching.Query, ProviderAnswers.SearXng(hit));

        // Act
        var result = await PostAsync(new { query = Searching.Query, sources = new[] { "news", "images" } }, 200);

        // Assert
        var body = Body(result);
        body["web"]!.AsArray().Should().BeEmpty();
        body["news"]![0]!["date"]!.GetValue<string>().Should().Be("2026-11-01T00:00:00");
        body["news"]![0]!["imageUrl"]!.GetValue<string>().Should().Be("https://a.test/a.jpg");
        body["images"]![0]!["url"]!.GetValue<string>().Should().Be("https://a.test/n");
    }

    [Fact]
    public async Task Given_A_SearXNG_Whose_Engines_All_Fail_Brave_Answers_And_A_Warning_Tells()
    {
        // Arrange
        Fixture.SearXngAnswers(Searching.Query, ProviderAnswers.SearXngWithout("duckduckgo"));
        Fixture.BraveAnswers(Searching.Query, ProviderAnswers.BraveWeb("https://a.test/"));

        // Act
        var result = await PostAsync(new { query = Searching.Query }, 200);

        // Assert
        var body = Body(result);
        body["provider"]!.GetValue<string>().Should().Be("brave");
        body["web"]!.AsArray().Should().ContainSingle();
        body["warnings"]![0]!.GetValue<string>().Should().Be(
            "SearXNG: found nothing, since engines it asked did not answer. Brave answered for web instead.");
    }

    [Fact]
    public async Task Given_More_Pages_Than_Paid_Calls_Its_Sources_Stop_At_The_Setting_Together()
    {
        // Arrange
        var asked = 0;
        Fixture.SearXngAnswers(Searching.Query, ProviderAnswers.SearXngWithout("duckduckgo"));
        Fixture.BraveAnswers(
            Searching.Query,
            context =>
            {
                var results = new[] { new { url = $"https://a.test/{Interlocked.Increment(ref asked)}", title = "A" } };
                return ProviderAnswers.Json(new { type = "search", web = new { results }, results })(context);
            });

        // Act
        var result = await PostAsync(new { query = Searching.Query, limit = 100, sources = new[] { "web", "news" } }, 200);

        // Assert
        var body = Body(result);
        asked.Should().Be(SearchingFixture.MaxPaidCalls);
        body["web"]!.AsArray().Should().NotBeEmpty();
        body["news"]!.AsArray().Should().NotBeEmpty();
    }

    [Fact]
    public async Task Given_Every_Provider_Failing_It_Is_Unavailable_Without_Their_Words()
    {
        // Arrange
        Fixture.SearXngAnswers(Searching.Query, ProviderAnswers.Json(new { message = Searching.Text }, 500));
        Fixture.BraveAnswers(Searching.Query, ProviderAnswers.Json(new { message = Searching.Text }, 500));

        // Act
        var result = await PostAsync(new { query = Searching.Query }, 503);
        var record = await Host.WaitForRecordAsync(result.RequestId, Ct);

        // Assert
        var body = Body(result);
        body["code"]!.GetValue<string>().Should().Be("search_unavailable");
        body["detail"]!.GetValue<string>().Should().Contain("SearXNG: answered with the error 500.");
        result.ReadAsText().Should().NotContainAny(Searching.Text, SearchingFixture.Key);
        record.ErrorCode.Should().Be("search_unavailable");
    }

    [Theory]
    [InlineData("""{ "query": "" }""")]
    [InlineData("""{ "query": "a", "limit": 101 }""")]
    [InlineData("""{ "query": "a", "sources": [] }""")]
    [InlineData("""{ "query": "a", "sources": ["videos"] }""")]
    [InlineData("""{ "query": "a", "timeRange": "hour" }""")]
    [InlineData("""{ "query": "a", "timeRange": { "from": "2026-02-01", "to": "2026-01-01" } }""")]
    [InlineData("""{ "query": "a", "country": "Austria" }""")]
    [InlineData("""{ "query": "a", "language": "zh-Hans" }""")]
    [InlineData("""{ "query": "a", "includeDomains": ["https://a.test/x"] }""")]
    [InlineData("""{ "query": "a", "excludeDomains": [null] }""")]
    [InlineData("""{ "query": "a", "timeoutMs": 1 }""")]
    [InlineData("""{ "query": "a", "scrape": { "request": { "timeoutMs": 1 } } }""")]
    [InlineData("""{ "query": "a", "categories": ["pdf"] }""")]
    [InlineData("""{ "query": "a", "location": "Vienna" }""")]
    [InlineData("""{ "limit": 5 }""")]
    [InlineData("null")]
    public async Task Given_A_Broken_Request_It_Is_Refused(string request)
    {
        // Arrange
        var key = await IssueKeyAsync();

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Post.Text(request).ToUrl(PostSearchEndpoint.Route);
            scenario.WithBearer(key.Secret);
            scenario.WithRequestHeader("content-type", "application/json");
            scenario.StatusCodeShouldBe(400);
        });

        // Assert
        Body(result)["code"]!.GetValue<string>().Should().Be("invalid_request");
    }

    [Fact]
    public async Task Given_A_Typo_In_The_Body_It_Is_No_Error_In_The_Log()
    {
        // Arrange
        var body = new Dictionary<string, object> { ["query"] = Searching.Query, [$"x{Searching.Key}"] = 1 };

        // Act
        await PostAsync(body, 400);

        // Assert
        var loud = Fixture.Logs.Lines.Where(line => line.StartsWith("Error") || line.StartsWith("Warning"));
        loud.Should().NotContain(line => line.Contains(Searching.Key));
        loud.Should().NotContain(line => line.Contains("JsonException"));
    }

    [Fact]
    public async Task Given_Only_Model_Formats_For_The_Hits_No_Provider_Is_Asked()
    {
        // Arrange
        var asked = false;
        Fixture.SearXngAnswers(Searching.Query, context =>
        {
            asked = true;
            return ProviderAnswers.SearXng()(context);
        });
        var scrape = new { formats = new[] { "summary" } };

        // Act
        var result = await PostAsync(new { query = Searching.Query, scrape }, 503);

        // Assert
        Body(result)["code"]!.GetValue<string>().Should().Be("llm_unavailable");
        asked.Should().BeFalse();
    }

    [Fact]
    public async Task Given_No_Key_Nothing_Is_Searched()
    {
        // Act & Assert
        await Host.Scenario(scenario =>
        {
            scenario.Post.Json(new { query = Searching.Query }).ToUrl(PostSearchEndpoint.Route);
            scenario.StatusCodeShouldBe(401);
        });
    }

    [Fact]
    public async Task Records_The_Query_And_No_Secret_Of_The_Scrape_Options()
    {
        // Arrange
        var headers = new Dictionary<string, string> { ["X-Api-Key"] = Searching.Text };
        var request = new { query = Searching.Query, scrape = new { request = new { headers } } };

        // Act
        var result = await PostAsync(request, 200);
        var record = await Host.WaitForRecordAsync(result.RequestId, Ct);

        // Assert
        record.Kind.Should().Be(RequestKind.Search);
        record.Outcome.Should().Be(RequestOutcome.Succeeded);
        record.Target.Should().Be(Searching.Query);
        record.Options.Should().Contain(Searching.Query);
        record.Options.Should().NotContain(Searching.Text);
    }

    [Theory]
    [InlineData("includeDomains")]
    [InlineData("excludeDomains")]
    [InlineData("country")]
    [InlineData("language")]
    public async Task Given_A_Login_In_The_Place_Of_A_Domain_Or_A_Code_The_Log_Keeps_No_Secret(string field)
    {
        // Arrange
        var login = $"anna:{Searching.Key}@shop.example";
        var request = new Dictionary<string, object>
        {
            ["query"] = Searching.Query,
            [field] = field.EndsWith("Domains", StringComparison.Ordinal) ? new[] { login } : login
        };

        // Act
        var result = await PostAsync(request, 400);
        var record = await Host.WaitForRecordAsync(result.RequestId, Ct);

        // Assert
        record.ErrorMessage.Should().StartWith(field);
        record.Options.Should().Contain("redacted");
        result.ReadAsText().Should().NotContain(Searching.Key);
        JsonSerializer.Serialize(record).Should().NotContain(Searching.Key);
    }

    [Fact]
    public async Task Given_Scraping_The_Hits_Carry_Markdown()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html($"<main><p>{Searching.Text}</p></main>"));
        Fixture.SearXngAnswers(
            Searching.Query, ProviderAnswers.SearXng(ProviderAnswers.SearXngHit(site.Url("/").AbsoluteUri)));

        // Act
        var result = await PostAsync(new { query = Searching.Query, scrape = new { } }, 200);

        // Assert
        var body = Body(result);
        body["web"]![0]!["page"]!["markdown"]!.GetValue<string>().Should().Contain(Searching.Text);
        body["warnings"]!.AsArray().Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Actions_For_The_Hits_It_Is_Refused_Before_A_Site_Is_Asked()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html($"<p>{Searching.Text}</p>"));
        Fixture.SearXngAnswers(
            Searching.Query, ProviderAnswers.SearXng(ProviderAnswers.SearXngHit(site.Url("/").AbsoluteUri)));
        var browser = new { actions = new[] { new { type = "press", key = "Enter" } } };

        // Act
        var result = await PostAsync(new { query = Searching.Query, scrape = new { browser } }, 400);

        // Assert
        site.Requests.Should().BeEmpty();
        Body(result)["errors"]!["scrape.browser.actions"]![0]!.GetValue<string>().Should()
            .Be("A search takes no actions: they would run on every site it finds.");
    }

    [Theory]
    [InlineData("Authorization")]
    [InlineData("cookie")]
    [InlineData("PROXY-AUTHORIZATION")]
    public async Task Given_Credentials_For_The_Hits_It_Is_Refused_Before_A_Site_Is_Asked(string header)
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html($"<p>{Searching.Text}</p>"));
        Fixture.SearXngAnswers(
            Searching.Query, ProviderAnswers.SearXng(ProviderAnswers.SearXngHit(site.Url("/").AbsoluteUri)));
        var headers = new Dictionary<string, string> { [header] = Searching.Key };

        // Act
        var result = await PostAsync(new { query = Searching.Query, scrape = new { request = new { headers } } }, 400);

        // Assert
        site.Requests.Should().BeEmpty();
        Body(result)["errors"]!["scrape.request.headers"]![0]!.GetValue<string>().Should().Be(
            "A search takes no `Authorization`, `Cookie` or `Proxy-Authorization`: "
            + "they would go to every site it finds.");
        result.ReadAsText().Should().NotContain(Searching.Key);
    }

    [Fact]
    public async Task Given_Screenshots_Of_The_Hits_Each_Link_Can_Be_Fetched()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html($"<p>{Searching.Text}</p>"));
        var hit = ProviderAnswers.SearXngHit(site.Url("/").AbsoluteUri);
        Fixture.SearXngAnswers(Searching.Query, ProviderAnswers.SearXng(hit));
        var request = new
        {
            query = Searching.Query,
            sources = new[] { "web", "news" },
            scrape = new { formats = new[] { "screenshot" } }
        };

        // Act
        var body = Body(await PostAsync(request, 200));

        // Assert
        foreach (var source in new[] { "web", "news" })
        {
            var link = body[source]![0]!["page"]!["screenshot"]!["url"]!.GetValue<string>();
            link.Should().StartWith("http://localhost/files/");
            await Host.Scenario(scenario => scenario.Get.Url(new Uri(link).AbsolutePath));
        }
    }

    [Fact]
    public async Task Given_A_Hit_That_Cannot_Be_Scraped_It_Stays_With_A_Warning()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html($"<p>{Searching.Text}</p>"));
        Fixture.SearXngAnswers(Searching.Query, ProviderAnswers.SearXng(
            ProviderAnswers.SearXngHit("http://169.254.169.254/latest/meta-data/?token=abc"),
            ProviderAnswers.SearXngHit(site.Url("/").AbsoluteUri)));

        // Act
        var result = await PostAsync(new { query = Searching.Query, scrape = new { } }, 200);

        // Assert
        var body = Body(result);
        body["web"]![0]!["page"].Should().BeNull();
        body["web"]![1]!["page"]!["markdown"]!.GetValue<string>().Should().Contain(Searching.Text);
        body["warnings"]!.AsArray().Should().ContainSingle();
        body["warnings"]![0]!.GetValue<string>().Should()
            .StartWith("Could not scrape http://169.254.169.254/latest/meta-data/: ");
    }

    [Fact]
    public async Task Given_A_Page_Slower_Than_The_Search_The_Answer_Comes_Without_It()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Held(gate.Task, SiteAnswers.Html("<p>Late</p>")));
        Fixture.SearXngAnswers(
            Searching.Query, ProviderAnswers.SearXng(ProviderAnswers.SearXngHit(site.Url("/").AbsoluteUri)));

        // Act
        var result = await PostAsync(new { query = Searching.Query, timeoutMs = 3_000, scrape = new { } }, 200);
        gate.SetResult();

        // Assert
        var body = Body(result);
        body["web"]!.AsArray().Should().ContainSingle();
        body["web"]![0]!["page"].Should().BeNull();
        body["warnings"]![0]!.GetValue<string>().Should()
            .Be("1 of 1 hits were not scraped: the search ran out of time.");
    }
}
