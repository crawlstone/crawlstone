using System.Text.Json;
using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Testing.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Infrastructure.Errors;

[Collection(nameof(AppTestCollection))]
public class ProblemResponseTests(AppFixture fixture) : TestBase(fixture)
{
    [Theory]
    [InlineData(ErrorCode.InvalidRequest, 400, "invalid_request")]
    [InlineData(ErrorCode.PaymentRequired, 402, "payment_required")]
    [InlineData(ErrorCode.BlockedAddress, 400, "blocked_address")]
    [InlineData(ErrorCode.RobotsDenied, 403, "robots_denied")]
    [InlineData(ErrorCode.NotFound, 404, "not_found")]
    [InlineData(ErrorCode.Timeout, 408, "timeout")]
    [InlineData(ErrorCode.RateLimited, 429, "rate_limited")]
    [InlineData(ErrorCode.DnsFailed, 502, "dns_failed")]
    [InlineData(ErrorCode.LlmUnavailable, 503, "llm_unavailable")]
    public async Task Given_A_CrawlstoneException_The_Catalog_Decides_The_Answer(
        ErrorCode code, int status, string wire)
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url($"/api/test/problem/{code}");
            scenario.StatusCodeShouldBe(status);
        });

        // Assert
        var problem = await ProblemOfAsync(result);
        var requestId = result.Context.Response.Headers[RequestIds.Header].ToString();

        result.Context.Response.ContentType.Should().StartWith("application/problem+json");
        problem.GetProperty("type").GetString().Should().Be($"https://crawlstone/errors/{wire}");
        problem.GetProperty("code").GetString().Should().Be(wire);
        problem.GetProperty("status").GetInt32().Should().Be(status);
        problem.GetProperty("detail").GetString().Should().Be(ProblemEndpoints.Message);
        problem.GetProperty("requestId").GetString().Should().Be(requestId);
    }

    [Theory]
    [InlineData(400, "The request cannot be read.")]
    [InlineData(401, "The API key is missing or not valid.")]
    [InlineData(403, "This API key may not do that.")]
    [InlineData(404, "There is nothing at this address.")]
    [InlineData(405, "This address does not take this method.")]
    [InlineData(409, "The request was refused.")]
    [InlineData(413, "The request body is too large.")]
    [InlineData(415, "The request body must be JSON")]
    [InlineData(429, "This API key has used up its requests for now.")]
    [InlineData(500, "Something went wrong in Crawlstone.")]
    public async Task Given_A_Status_Without_A_Body_Its_Problem_Has_A_Sentence(int status, string sentence)
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url($"/api/test/bare/{status}");
            scenario.StatusCodeShouldBe(status);
        });

        // Assert
        var problem = await ProblemOfAsync(result);
        problem.GetProperty("detail").GetString().Should().StartWith(sentence);
    }

    [Theory]
    [InlineData(401, "You are not signed in, or your session has ended.")]
    [InlineData(403, "You may not do that.")]
    public async Task Given_A_Refusal_Outside_The_Api_Its_Sentence_Names_No_Key(int status, string sentence)
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Post.Url($"/test/bare/{status}");
            scenario.StatusCodeShouldBe(status);
        });

        // Assert
        var problem = await ProblemOfAsync(result);
        problem.GetProperty("detail").GetString().Should().Be(sentence);
    }

    [Fact]
    public async Task Given_A_CrawlstoneException_With_A_Cause_The_Cause_Stays_Inside()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url($"/api/test/problem/{ErrorCode.Internal}");
            scenario.StatusCodeShouldBe(500);
        });

        // Assert
        var body = await result.ReadAsTextAsync();
        body.Should().NotContain(ProblemEndpoints.Secret);
    }

    [Fact]
    public async Task Given_Validation_Details_They_Are_Listed_By_Field()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url($"/api/test/problem/{ErrorCode.InvalidRequest}");
            scenario.StatusCodeShouldBe(400);
        });

        // Assert
        var problem = await ProblemOfAsync(result);
        problem.GetProperty("errors").GetProperty("url")[0].GetString().Should().Be("Required");
    }

    [Fact]
    public async Task Given_A_Limit_The_Answer_Says_When_To_Come_Back()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url($"/api/test/problem/{ErrorCode.RateLimited}");
            scenario.StatusCodeShouldBe(429);
        });

        // Assert
        result.Context.Response.Headers.RetryAfter.ToString().Should().Be("2");
    }

    [Theory]
    [InlineData("{ \"name\": ")]
    [InlineData("{ \"name\": \"a\", \"count\": \"secret-inner-text\" }")]
    [InlineData("[]")]
    public async Task Given_A_Body_That_Cannot_Be_Read_The_Answer_Quotes_No_Exception(string body)
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Post
                .Text(body)
                .ToUrl(ProblemEndpoints.Body);

            scenario.WithRequestHeader("content-type", "application/json");
            scenario.StatusCodeShouldBe(400);
        });

        // Assert
        var text = await result.ReadAsTextAsync();
        text.Should().Contain("\"code\":\"invalid_request\"");
        text.Should().NotContain("JsonException");
        text.Should().NotContain("System.");
        text.Should().NotContain(ProblemEndpoints.Secret);
    }

    [Fact]
    public async Task Given_A_Content_Type_No_One_Reads_The_Answer_Names_The_Right_One()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(ProblemEndpoints.OtherContentType);
            scenario.StatusCodeShouldBe(415);
        });

        // Assert
        var problem = await ProblemOfAsync(result);
        problem.GetProperty("code").GetString().Should().Be("invalid_request");
        problem.GetProperty("detail").GetString().Should().Be(
            "The request body must be JSON, sent with the header `Content-Type: application/json`.");
    }

    [Fact]
    public async Task Given_A_Route_Nothing_Serves_The_Problem_Has_A_Code()
    {
        // Arrange
        var issued = await IssueAsync();

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url("/api/v1/nothing");
            scenario.WithBearer(issued.Secret);
            scenario.StatusCodeShouldBe(404);
        });

        // Assert
        var problem = await ProblemOfAsync(result);
        problem.GetProperty("code").GetString().Should().Be("not_found");
        problem.GetProperty("requestId").GetString().Should().NotBeEmpty();
    }

    [Fact]
    public async Task Given_A_Method_The_Route_Does_Not_Take_The_Problem_Has_A_Code()
    {
        // Arrange
        var issued = await IssueAsync();

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Delete.Url("/api/v1/status");
            scenario.WithBearer(issued.Secret);
            scenario.StatusCodeShouldBe(405);
        });

        // Assert
        var problem = await ProblemOfAsync(result);
        problem.GetProperty("code").GetString().Should().Be("method_not_allowed");
        problem.GetProperty("type").GetString().Should().Be("https://crawlstone/errors/method_not_allowed");
    }

    [Theory]
    [InlineData("/api/v1/nothing", 404)]
    [InlineData("/api/test/problem/RateLimited", 429)]
    public async Task Given_A_Caller_That_Accepts_No_Json_The_Problem_Still_Has_The_Request_Id(string url, int status)
    {
        // Arrange
        var issued = await IssueAsync();

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(url);
            scenario.WithBearer(issued.Secret);
            scenario.WithRequestHeader("accept", "text/plain");
            scenario.StatusCodeShouldBe(status);
        });

        // Assert
        var problem = await ProblemOfAsync(result);
        var requestId = result.Context.Response.Headers[RequestIds.Header].ToString();

        result.Context.Response.ContentType.Should().StartWith("application/problem+json");
        problem.GetProperty("requestId").GetString().Should().Be(requestId);
    }

    [Fact]
    public async Task Given_A_Route_Of_A_Program_No_Page_Answers()
    {
        // Arrange
        var issued = await IssueAsync();

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url("/files/a/b");
            scenario.WithBearer(issued.Secret);
            scenario.StatusCodeShouldBe(404);
        });

        // Assert
        result.Context.Response.ContentType.Should().StartWith("application/problem+json");
    }

    // A route that is nothing is closed like any other, so what it answers takes a key
    private Task<IssuedApiKey> IssueAsync()
    {
        var key = Data.Of<ApiKeyTestData>();
        var member = new Caller(CallerKind.User, null, key.Member);

        return Host.Services
            .GetRequiredService<ApiKeyAdministration>()
            .IssueAsync(new IssueApiKey(key.Name), member, Ct);
    }

    private static async Task<JsonElement> ProblemOfAsync(IScenarioResult result)
    {
        var text = await result.ReadAsTextAsync();
        return JsonDocument.Parse(text).RootElement;
    }
}
