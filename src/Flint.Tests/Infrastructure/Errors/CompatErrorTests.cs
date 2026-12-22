using Flint.Features.ApiKeys;
using Flint.Infrastructure.Callers;
using Flint.Infrastructure.Errors;
using Flint.Tests.Features.ApiKeys.Support;
using Flint.Tests.Infrastructure.Errors.Support;
using Flint.Tests.Testing.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Infrastructure.Errors;

// Whoever refuses a `/v2` request, the Firecrawl SDK can read why
[Collection(nameof(AppTestCollection))]
public class CompatErrorTests(AppFixture fixture) : TestBase(fixture)
{
    private ApiKeyTestData Key => Data.Of<ApiKeyTestData>();

    [Theory]
    [InlineData(ErrorCode.InvalidRequest, 400, "INVALID_REQUEST")]
    [InlineData(ErrorCode.Unauthorized, 401, "UNAUTHORIZED")]
    [InlineData(ErrorCode.Forbidden, 403, "FORBIDDEN")]
    [InlineData(ErrorCode.MethodNotAllowed, 405, "METHOD_NOT_ALLOWED")]
    [InlineData(ErrorCode.BlockedAddress, 400, "BLOCKED_ADDRESS")]
    [InlineData(ErrorCode.RobotsDenied, 403, "ROBOTS_DENIED")]
    [InlineData(ErrorCode.NotFound, 404, "NOT_FOUND")]
    [InlineData(ErrorCode.NotCached, 404, "SCRAPE_NO_CACHED_DATA")]
    [InlineData(ErrorCode.IdempotencyConflict, 400, "IDEMPOTENCY_CONFLICT")]
    [InlineData(ErrorCode.Timeout, 408, "SCRAPE_TIMEOUT")]
    [InlineData(ErrorCode.TooLarge, 413, "TOO_LARGE")]
    [InlineData(ErrorCode.Unprocessable, 422, "UNPROCESSABLE")]
    [InlineData(ErrorCode.RateLimited, 429, "RATE_LIMITED")]
    [InlineData(ErrorCode.DnsFailed, 422, "DNS_FAILED")]
    [InlineData(ErrorCode.ConnectionFailed, 422, "CONNECTION_FAILED")]
    [InlineData(ErrorCode.TlsFailed, 422, "TLS_FAILED")]
    [InlineData(ErrorCode.LlmUnavailable, 503, "LLM_UNAVAILABLE")]
    [InlineData(ErrorCode.SearchUnavailable, 503, "SEARCH_UNAVAILABLE")]
    [InlineData(ErrorCode.Internal, 500, "INTERNAL")]
    public async Task Given_A_FlintException_The_Catalog_Decides_The_Answer(ErrorCode code, int status, string wire)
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
    [InlineData(402, "INVALID_REQUEST")]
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
    [InlineData(503, "INTERNAL")]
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

    [Theory]
    [InlineData("/v2")]
    [InlineData("/v2/nothing")]
    [InlineData("/V2/extract")]
    [InlineData("/v2/scrape/0197f0a0-0000-7000-8000-000000000000")]
    public async Task Given_A_Route_Flint_Does_Not_Have_The_Answer_Says_So(string url)
    {
        // Act
        var result = await GetAsync(url, 404);

        // Assert
        var sentence = result.Assert.CompatError("NOT_FOUND");
        sentence.Should().Be("Flint does not support this endpoint");
    }

    [Fact]
    public async Task Given_A_Caller_That_Accepts_No_Json_The_Body_Is_The_Same()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url("/v2/nothing");
            scenario.WithRequestHeader("accept", "text/html");
            scenario.StatusCodeShouldBe(404);
        });

        // Assert
        result.Assert.CompatError("NOT_FOUND");
    }

    [Fact]
    public async Task Given_A_Method_The_Route_Does_Not_Take_The_Answer_Is_405()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Delete.Url(CompatFailureEndpoints.Unhandled);
            scenario.StatusCodeShouldBe(405);
        });

        // Assert
        result.Assert.CompatError("METHOD_NOT_ALLOWED");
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
    [InlineData("Bearer fc-0123456789abcdef0123456789abcdef")]
    [InlineData("Bearer ")]
    [InlineData("Basic Zmxpbn Q6")]
    public async Task Given_A_Key_That_Is_Not_Flints_The_Answer_Names_No_Reason(string authorization)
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
    public async Task Given_A_Key_Where_A_Member_Is_Needed_The_Answer_Is_403()
    {
        // Arrange
        var key = await IssueAsync(requestsPerMinute: null);

        // Act
        var result = await GetAsync(CompatFailureEndpoints.ForMembers, 403, key);

        // Assert
        result.Assert.CompatError("FORBIDDEN");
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
