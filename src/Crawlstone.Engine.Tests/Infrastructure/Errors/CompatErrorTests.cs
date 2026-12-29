using System.Text.Json;
using System.Text.Json.Nodes;
using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Json;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Tests.Activity.Support;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Infrastructure.Errors.Support;
using Crawlstone.Engine.Tests.Testing.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Infrastructure.Errors;

// Whoever refuses a `/v2` request, the Firecrawl SDK can read why
[Collection(nameof(AppTestCollection))]
public class CompatErrorTests(AppFixture fixture) : TestBase(fixture)
{
    private ApiKeyTestData Key => Data.Of<ApiKeyTestData>();

    [Theory]
    [InlineData(ErrorCode.InvalidRequest, 400, "INVALID_REQUEST")]
    [InlineData(ErrorCode.Unauthorized, 401, "UNAUTHORIZED")]
    [InlineData(ErrorCode.PaymentRequired, 402, "PAYMENT_REQUIRED")]
    [InlineData(ErrorCode.Forbidden, 403, "FORBIDDEN")]
    [InlineData(ErrorCode.MethodNotAllowed, 405, "METHOD_NOT_ALLOWED")]
    [InlineData(ErrorCode.BlockedAddress, 400, "BLOCKED_ADDRESS")]
    [InlineData(ErrorCode.RobotsDenied, 403, "ROBOTS_DENIED")]
    [InlineData(ErrorCode.NotFound, 404, "NOT_FOUND")]
    [InlineData(ErrorCode.Gone, 410, "GONE")]
    [InlineData(ErrorCode.NotCached, 404, "SCRAPE_NO_CACHED_DATA")]
    [InlineData(ErrorCode.LockdownMiss, 404, "SCRAPE_LOCKDOWN_CACHE_MISS")]
    [InlineData(ErrorCode.IdempotencyConflict, 400, "IDEMPOTENCY_CONFLICT")]
    [InlineData(ErrorCode.Timeout, 408, "SCRAPE_TIMEOUT")]
    [InlineData(ErrorCode.TooLarge, 413, "TOO_LARGE")]
    [InlineData(ErrorCode.Unprocessable, 422, "UNPROCESSABLE")]
    [InlineData(ErrorCode.RateLimited, 429, "RATE_LIMITED")]
    [InlineData(ErrorCode.DnsFailed, 422, "SCRAPE_DNS_RESOLUTION_ERROR")]
    [InlineData(ErrorCode.ConnectionFailed, 422, "CONNECTION_FAILED")]
    [InlineData(ErrorCode.TlsFailed, 422, "SCRAPE_SSL_ERROR")]
    [InlineData(ErrorCode.LlmUnavailable, 503, "LLM_UNAVAILABLE")]
    [InlineData(ErrorCode.SearchUnavailable, 503, "SEARCH_UNAVAILABLE")]
    [InlineData(ErrorCode.Unavailable, 503, "UNAVAILABLE")]
    [InlineData(ErrorCode.Internal, 500, "INTERNAL")]
    public async Task Given_A_CrawlstoneException_The_Catalog_Decides_The_Answer(
        ErrorCode code, int status, string wire)
    {
        // Act
        var result = await GetAsync($"/v2/test/problem/{code}", status);

        // Assert
        var sentence = result.Assert.CompatError(wire);
        sentence.Should().Be(ProblemEndpoints.Message);
    }

    [Theory]
    [InlineData(400, "INVALID_REQUEST")]
    [InlineData(401, "UNAUTHORIZED")]
    [InlineData(402, "PAYMENT_REQUIRED")]
    [InlineData(403, "FORBIDDEN")]
    [InlineData(404, "NOT_FOUND")]
    [InlineData(405, "METHOD_NOT_ALLOWED")]
    [InlineData(406, "INVALID_REQUEST")]
    [InlineData(408, "SCRAPE_TIMEOUT")]
    [InlineData(413, "TOO_LARGE")]
    [InlineData(415, "INVALID_REQUEST")]
    [InlineData(422, "UNPROCESSABLE")]
    [InlineData(429, "RATE_LIMITED")]
    [InlineData(500, "INTERNAL")]
    [InlineData(503, "UNAVAILABLE")]
    public async Task Given_A_Status_Without_A_Body_It_Gets_One(int status, string wire)
    {
        // Act
        var result = await GetAsync($"/v2/test/status/{status}", status);

        // Assert
        result.Assert.CompatError(wire);
    }

    [Theory]
    [InlineData(400, "INVALID_REQUEST")]
    [InlineData(413, "TOO_LARGE")]
    public async Task Given_A_Body_The_Server_Refuses_The_Answer_Quotes_No_Exception(int status, string wire)
    {
        // Act
        var result = await GetAsync($"/v2/test/unreadable/{status}", status);

        // Assert
        result.Assert.CompatError(wire);
    }

    [Theory]
    [InlineData(CompatFailureEndpoints.Unhandled, 500, "INTERNAL")]
    [InlineData(CompatFailureEndpoints.Problem, 422, "UNPROCESSABLE")]
    [InlineData(CompatFailureEndpoints.NotConfigured, 400, "LLM_UNAVAILABLE")]
    public async Task Given_An_Endpoint_That_Fails_The_Sdk_Can_Read_It(string url, int status, string wire)
    {
        // Act
        var result = await GetAsync(url, status);

        // Assert
        result.Assert.CompatError(wire);
    }

    [Fact]
    public async Task Given_A_Caller_That_Accepts_No_Json_The_Body_Is_The_Same()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(CompatFailureEndpoints.Unhandled);
            scenario.WithRequestHeader("accept", "text/html");
            scenario.StatusCodeShouldBe(500);
        });

        // Assert
        result.Assert.CompatError("INTERNAL");
    }

    [Fact]
    public async Task Given_Validation_Details_They_Are_A_List()
    {
        // Act
        var result = await GetAsync($"/v2/test/problem/{ErrorCode.InvalidRequest}", 400);

        // Assert
        result.Assert.CompatRefusal("url");
    }

    [Theory]
    [InlineData(ErrorCode.Timeout, 408, true)]
    [InlineData(ErrorCode.DnsFailed, 422, true)]
    [InlineData(ErrorCode.Internal, 500, true)]
    [InlineData(ErrorCode.InvalidRequest, 400, false)]
    [InlineData(ErrorCode.NotFound, 404, false)]
    public async Task Given_Work_That_Failed_On_Its_Way_The_Answer_Has_The_Id_Of_The_Request_Log(
        ErrorCode code, int status, bool hasId)
    {
        // Act
        var result = await GetAsync($"/v2/test/problem/{code}", status);

        // Assert
        var id = JsonNode.Parse(result.ReadAsText())!["jobId"]?.GetValue<Guid>();
        id.Should().Be(hasId ? result.RequestId : null);
    }

    [Theory]
    [InlineData("url", """["url"]""")]
    [InlineData("formats[1].quality", """["formats",1,"quality"]""")]
    [InlineData("headers.X-Key…", """["headers","X-Key…"]""")]
    [InlineData("headers.5", """["headers","5"]""")]
    public void Given_A_Field_Its_Path_Is_The_List_Of_Names_And_Indexes_The_Sdks_Read(string field, string path)
    {
        // Act
        var detail = CompatErrorDetail.Of(field, "");

        // Assert
        var expected = JsonNode.Parse(path);
        var actual = JsonSerializer.SerializeToNode(detail.Path, CrawlstoneJson.Options);
        JsonNode.DeepEquals(actual, expected).Should().BeTrue($"{actual}");
    }

    [Theory]
    [InlineData("Bearer fc-0123456789abcdef0123456789abcdef")]
    [InlineData("Bearer ")]
    [InlineData("Basic Zmxpbn Q6")]
    public async Task Given_A_Key_That_Is_Not_Crawlstones_The_Answer_Names_No_Reason(string authorization)
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(CompatFailureEndpoints.ForKeys);
            scenario.WithAuthorization(authorization);
            scenario.StatusCodeShouldBe(401);
        });

        // Assert
        var sentence = result.Assert.CompatError("UNAUTHORIZED");
        sentence.Should().Be("Unauthorized: the API key is missing or not valid.");
    }

    [Fact]
    public async Task Given_A_Key_Over_Its_Limit_The_Answer_Is_429_And_Says_When_To_Come_Back()
    {
        // Arrange
        var key = await IssueAsync(requestsPerMinute: 1);
        await GetAsync(CompatFailureEndpoints.ForKeys, 200, key);

        // Act
        var result = await GetAsync(CompatFailureEndpoints.ForKeys, 429, key);

        // Assert
        result.Assert.CompatError("RATE_LIMITED");
        result.Context.Response.Headers.RetryAfter.ToString().Should().Be("60");
    }

    private Task<IScenarioResult> GetAsync(string url, int status, IssuedApiKey? key = null) =>
        Host.Scenario(scenario =>
        {
            scenario.Get.Url(url);
            if (key is not null) scenario.WithBearer(key.Secret);
            scenario.StatusCodeShouldBe(status);
        });

    private Task<IssuedApiKey> IssueAsync(int? requestsPerMinute)
    {
        var member = new Caller(CallerKind.User, null, Key.Member);

        return Host.Services
            .GetRequiredService<ApiKeyAdministration>()
            .IssueAsync(new IssueApiKey(Key.Name, requestsPerMinute), member, Ct);
    }
}
