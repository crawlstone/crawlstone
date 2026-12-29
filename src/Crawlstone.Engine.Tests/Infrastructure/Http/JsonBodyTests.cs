using System.Text.Json.Nodes;
using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.ApiKeys.Secrets;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Search.Support;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Infrastructure.Http;

[Collection(nameof(AppTestCollection))]
public class JsonBodyTests(AppFixture fixture) : TestBase(fixture)
{
    private const string Scrape = "/api/v1/scrape";

    private const string Search = "/api/v1/search";

    private const string Formats =
        "`markdown`, `html`, `rawHtml`, `rawBase64`, `links`, `images`, `emails`, `phoneNumbers`, `attributes`, "
        + "`screenshot`, `json`, `summary`, `question` and `highlights`";

    [Theory]
    [InlineData(Scrape, """{"url":"https://a.test","urll":1}""", "urll",
        "`urll` is no field here. Known are `url`, `formats`, `content`, `browser`, `request`, `cache` and `documents`.")]
    [InlineData(Scrape, """{"url":"https://a.test","cache":{"maxAge":1}}""", "cache.maxAge",
        "`cache.maxAge` is no field here. Known are `maxAgeMs`, `minAgeMs` and `store`.")]
    [InlineData(Scrape, """{"url":"https://a.test","formats":[{"type":"json","shema":{}}]}""", "formats[0].shema",
        "`formats[0].shema` is no field here. Known are `type`, `schema` and `prompt`.")]
    [InlineData("/api/v1/batches", """{"urls":[],"concurency":2}""", "concurency",
        "`concurency` is no field here. Known are `urls`, `ignoreInvalidUrls`, `concurrency`, `scrape` and `webhook`.")]
    public async Task Given_An_Unknown_Field_It_Is_Named_With_Those_There_Are(
        string route, string body, string field, string message)
    {
        // Act
        var problem = await RefusedAsync(route, body);

        // Assert
        problem["detail"]!.GetValue<string>().Should().Be(message);
        problem["errors"]![field]![0]!.GetValue<string>().Should().Be(message);
    }

    [Theory]
    [InlineData(Scrape, "{}", "url", "`url` is required.")]
    [InlineData(Search, "{}", "query", "`query` is required.")]
    [InlineData("/api/v1/crawls", "{}", "url", "`url` is required.")]
    [InlineData("/api/v1/batches", "{}", "urls", "`urls` is required.")]
    [InlineData("/api/v1/map", "{}", "url", "`url` is required.")]
    [InlineData("/api/v1/crawls", """{"url":"https://a.test","webhook":{}}""", "webhook.url",
        "`webhook.url` is required.")]
    [InlineData(Scrape, """{"url":null}""", "url", "`url` must not be null.")]
    [InlineData(Search, """{"query":"a","sources":null}""", "sources", "`sources` must not be null.")]
    public async Task Given_A_Missing_Field_It_Is_Named(string route, string body, string field, string message)
    {
        // Act
        var problem = await RefusedAsync(route, body);

        // Assert
        problem["errors"]![field]![0]!.GetValue<string>().Should().Be(message);
    }

    [Theory]
    [InlineData("limit", "\"s3cret\"", "`limit` must be a whole number.")]
    [InlineData("limit", "1.5", "`limit` must be a whole number.")]
    [InlineData("limit", "99999999999", "`limit` must be a whole number of at most 2147483647.")]
    [InlineData("query", "[\"s3cret\"]", "`query` must be a text.")]
    [InlineData("query", "\"\\ud800\"", "`query` holds characters that are no valid Unicode.")]
    [InlineData("safeSearch", "\"s3cret\"", "`safeSearch` must be `true` or `false`.")]
    [InlineData("sources", "\"s3cret\"", "`sources` must be a list.")]
    [InlineData("scrape", "\"s3cret\"", "`scrape` must be an object.")]
    [InlineData("timeRange", "\"s3cret\"",
        "`timeRange` must be `day`, `week`, `month`, `year`, or an object with the days `from` and `to`.")]
    public async Task Given_A_Value_Of_Another_Kind_The_Answer_Says_What_Is_Allowed(
        string field, string value, string message)
    {
        // Act
        var problem = await RefusedAsync(Search, $$"""{"query":"a","{{field}}":{{value}}}""");

        // Assert
        problem["detail"]!.GetValue<string>().Should().Be(message);
        problem["errors"]![field]![0]!.GetValue<string>().Should().Be(message);
        problem.ToJsonString().Should().NotContain("s3cret");
    }

    [Theory]
    [InlineData(Search, """{"query":"a","sources":["web","s3cret"]}""", "sources[1]",
        "`sources[1]` must be one of `web`, `news` and `images`.")]
    [InlineData(Scrape, """{"url":"https://a.test","formats":["s3cret"]}""", "formats[0]",
        $"`formats[0]` must be one of {Formats}.")]
    [InlineData(Scrape, """{"url":"https://a.test","formats":[{"type":"s3cret"}]}""", "formats[0].type",
        $"`formats[0].type` must be one of {Formats}.")]
    [InlineData(Scrape, """{"url":"https://a.test","browser":{"actions":[{"type":"s3cret"}]}}""",
        "browser.actions[0].type",
        "`browser.actions[0].type` must be one of `wait`, `click`, `type`, `press`, `scroll`, `screenshot`, `scrape`, "
        + "`script` and `pdf`.")]
    [InlineData(Scrape, """{"url":"https://a.test","browser":{"actions":[{"type":"scroll","amount":"s3cret"}]}}""",
        "browser.actions[0].amount",
        "`browser.actions[0].amount` must be a whole number of pixels, `viewport` or `max`.")]
    [InlineData(Scrape, """{"url":"https://a.test","request":{"headers":{"X-Token":["s3cret"]}}}""",
        "request.headers.X-Token", "`request.headers.X-Token` must be a text.")]
    public async Task Given_A_Wrong_Value_Deep_Inside_Its_Place_Is_Named(
        string route, string body, string field, string message)
    {
        // Act
        var problem = await RefusedAsync(route, body);

        // Assert
        problem["errors"]![field]![0]!.GetValue<string>().Should().Be(message);
        problem.ToJsonString().Should().NotContain("s3cret");
    }

    [Theory]
    [InlineData("", "The request body is empty. Send a JSON object.")]
    [InlineData("{\"url\":\n  s3cret}", "The request body is not valid JSON: line 2, position 3.")]
    [InlineData("{\"url\":", "The request body is not valid JSON: line 1, position 8.")]
    [InlineData("[]", "The request body must be a JSON object.")]
    [InlineData("\"s3cret\"", "The request body must be a JSON object.")]
    public async Task Given_No_Json_Object_The_Answer_Says_So(string body, string message)
    {
        // Act
        var problem = await RefusedAsync(Scrape, body);

        // Assert
        problem["detail"]!.GetValue<string>().Should().Be(message);
        problem.ToJsonString().Should().NotContain("s3cret");
    }

    [Fact]
    public async Task Given_The_Content_Type_Of_A_Form_Every_Route_Asks_For_Json()
    {
        // Arrange
        var key = await IssueKeyAsync();
        var routes = Host.Services
            .GetServices<EndpointDataSource>()
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText!.StartsWith("/api/v1/", StringComparison.Ordinal))
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAcceptsMetadata>() is not null)
            .Select(endpoint => endpoint.RoutePattern.RawText!)
            .ToList();

        // Act & Assert
        routes.Should().Contain([Scrape, Search, "/api/v1/map", "/api/v1/crawls", "/api/v1/batches"]);
        foreach (var route in routes)
        {
            var result = await Host.Scenario(scenario =>
            {
                scenario.Post.Text("""{"url":"a.test"}""").ToUrl(route);
                scenario.WithBearer(key);
                scenario.WithRequestHeader("content-type", "application/x-www-form-urlencoded");
                scenario.StatusCodeShouldBe(415);
            });

            var body = await result.ReadAsTextAsync();
            body.Should().Contain("sent with the header `Content-Type: application/json`", route);
        }
    }

    [Fact]
    public async Task Given_Several_Mistakes_Each_Is_Named()
    {
        // Act
        var problem = await RefusedAsync(Search, """{"limit":"ten","safe":true}""");

        // Assert
        var fields = problem["errors"]!.AsObject().Select(error => error.Key);
        fields.Should().BeEquivalentTo("limit", "safe", "query");
    }

    [Fact]
    public async Task Given_A_Wrong_Body_The_Answer_Names_No_Type_Of_Crawlstone()
    {
        // Act
        var problem = await RefusedAsync(Scrape, """{"url":7,"formats":[{"type":"screenshot","quality":"a"}]}""");

        // Assert
        problem["errors"]!.AsObject().Should().HaveCount(2);
        problem["lineNumber"].Should().BeNull();
        problem.ToJsonString().Should().NotContain("Crawlstone.");
        problem.ToJsonString().Should().NotContain("System.");
    }

    [Theory]
    [InlineData("""{"url":"https://a.test","LINE":""}""", "Authorization…")]
    [InlineData("""{"url":"https://a.test","cache":{"LINE":""}}""", "cache.Authorization…")]
    [InlineData("""{"url":"https://a.test","request":{"headers":{"LINE":5}}}""", "request.headers.Authorization…")]
    [InlineData("""{"url":"https://a.test","formats":[{"type":"json","LINE":1,"LINE":1}]}""",
        "formats[0].Authorization…")]
    public async Task Given_A_Header_Line_As_A_Name_It_Is_Told_Without_Its_Value(string body, string field)
    {
        // Act
        var problem = await RefusedAsync(Scrape, body.Replace("LINE", "Authorization: Bearer s3cret"));

        // Assert
        problem.ToJsonString().Should().NotContain("s3cret");
        problem["errors"]!.AsObject().Select(error => error.Key).Should().Equal(field);
    }

    [Theory]
    [InlineData("""{"url":"https://a.test"," url":1,"Öl":1,"":1}""", "",
        "(field 2, whose name cannot be repeated)", "(field 3, whose name cannot be repeated)",
        "(field 4, whose name cannot be repeated)")]
    [InlineData("""{"url":"https://a.test","request":{"headers":{"A":"b"," C":5,"Ö":5}}}""", "request.headers.",
        "(field 2, whose name cannot be repeated)", "(field 3, whose name cannot be repeated)")]
    public async Task Given_Names_Of_Which_Nothing_May_Be_Told_Each_Field_Is_Told_By_Its_Place(
        string body, string path, params string[] fields)
    {
        // Act
        var problem = await RefusedAsync(Scrape, body);

        // Assert
        problem["errors"]!.AsObject().Select(error => error.Key).Should().Equal(fields.Select(field => path + field));
    }

    [Fact]
    public async Task Given_A_Name_Without_End_It_Is_Cut()
    {
        // Arrange
        var name = new string('a', 5_000);

        // Act
        var problem = await RefusedAsync(Scrape, $$"""{"{{name}}\n":1}""");

        // Assert
        problem["detail"]!.GetValue<string>().Should().StartWith($"`{name[..50]}…` is no field here.");
        problem.ToJsonString().Length.Should().BeLessThan(1_000);
    }

    private async Task<ApiKeySecret> IssueKeyAsync()
    {
        var issued = await Host.Services
            .GetRequiredService<ApiKeyAdministration>()
            .IssueAsync(new IssueApiKey(Data.Of<SearchingTestData>().Title), new(CallerKind.User, null, "Anna Gruber"), Ct);

        return issued.Secret;
    }

    private async Task<JsonNode> RefusedAsync(string route, string body)
    {
        var key = await IssueKeyAsync();

        var result = await Host.Scenario(scenario =>
        {
            scenario.Post.Text(body).ToUrl(route);
            scenario.WithBearer(key);
            scenario.WithRequestHeader("content-type", "application/json");
            scenario.StatusCodeShouldBe(400);
        });

        var problem = JsonNode.Parse(await result.ReadAsTextAsync())!;
        problem["code"]!.GetValue<string>().Should().Be("invalid_request");

        return problem;
    }
}
