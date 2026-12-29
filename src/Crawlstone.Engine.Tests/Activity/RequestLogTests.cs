using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Tests.Activity.Support;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Testing.Http;
using Microsoft.AspNetCore.TestHost;

namespace Crawlstone.Engine.Tests.Activity;

public class RequestLogTests(ActivityFixture fixture) : ActivityTestBase(fixture)
{
    [Fact]
    public async Task Records_A_Call_Under_Its_Request_Id()
    {
        // Arrange
        var key = await IssueKeyAsync();

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Post
                .Json(new ProblemBody(Requests.Page.Default.AbsoluteUri, 1))
                .ToUrl(RecordedEndpoints.Working);

            scenario.WithBearer(key.Secret);
        });

        var record = await RecordOfAsync(result);

        // Assert
        record.Kind.Should().Be(RequestKind.Map);
        record.Outcome.Should().Be(RequestOutcome.Succeeded);
        record.At.Should().Be(Fixture.Clock.GetUtcNow());
        record.Target.Should().Be(Requests.Page.Default.AbsoluteUri);
        record.Host.Should().Be("shop.example");
        record.Options.Should().Be("{}");
        record.Warnings.Should().Equal("Done with a warning.");
        record.CallerKind.Should().Be(CallerKind.ApiKey);
        record.CallerName.Should().Be(Requests.KeyName);
        record.KeyId.Should().Be(key.Id);
        record.ErrorCode.Should().BeNull();
        record.ProxyBytes.Should().BeNull();
    }

    [Fact]
    public async Task Given_A_Scrape_Of_A_Host_Of_3000_Characters_It_Is_In_The_Log()
    {
        // Arrange
        var key = await IssueKeyAsync();
        var address = $"https://{Requests.LongHost}/";

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Post.Json(new { url = address }).ToUrl("/api/v1/scrape");
            scenario.WithBearer(key.Secret);
            scenario.IgnoreStatusCode();
        });

        var record = await RecordOfAsync(result);

        // Assert
        record.Kind.Should().Be(RequestKind.Scrape);
        record.Host.Should().HaveLength(253);
    }

    [Fact]
    public async Task Given_A_Failure_The_Record_Has_Its_Code_And_Message()
    {
        // Arrange
        var key = await IssueKeyAsync();

        // Act
        var result = await GetAsync(key, RecordedEndpoints.Failing);
        var record = await RecordOfAsync(result);

        // Assert
        record.Outcome.Should().Be(RequestOutcome.Failed);
        record.ErrorCode.Should().Be("dns_failed");
        record.ErrorMessage.Should().Be("There is no such host.");
    }

    [Fact]
    public async Task Given_A_Crash_The_Record_Quotes_No_Exception()
    {
        // Arrange
        var key = await IssueKeyAsync();

        // Act
        var result = await GetAsync(key, RecordedEndpoints.Crashing);
        var record = await RecordOfAsync(result);

        // Assert
        result.Context.Response.StatusCode.Should().Be(500);
        record.Outcome.Should().Be(RequestOutcome.Failed);
        record.ErrorCode.Should().Be("internal");
        record.ErrorMessage.Should().NotContain(RecordedEndpoints.Secret);
    }

    [Fact]
    public async Task Given_A_Body_That_Cannot_Be_Read_The_Call_Is_Recorded_Too()
    {
        // Arrange
        var key = await IssueKeyAsync();

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Post
                .Text("{ \"name\": ")
                .ToUrl(RecordedEndpoints.Working);

            scenario.WithBearer(key.Secret);
            scenario.WithRequestHeader("content-type", "application/json");
            scenario.StatusCodeShouldBe(400);
        });

        var record = await RecordOfAsync(result);

        // Assert
        record.Outcome.Should().Be(RequestOutcome.Failed);
        record.ErrorCode.Should().Be("invalid_request");
        record.Target.Should().BeNull();
    }

    [Fact]
    public async Task Given_A_Key_Over_Its_Limit_The_Refused_Call_Is_Recorded()
    {
        // Arrange
        var key = await IssueKeyAsync();

        for (var request = 0; request < ActivityFixture.RequestsPerMinute; request++)
        {
            await GetAsync(key, RecordedEndpoints.Unrecorded);
        }

        // Act
        var result = await GetAsync(key, RecordedEndpoints.Failing);
        var record = await RecordOfAsync(result);

        // Assert
        result.Context.Response.StatusCode.Should().Be(429);
        record.Outcome.Should().Be(RequestOutcome.Failed);
        record.ErrorCode.Should().Be("rate_limited");
        record.KeyId.Should().Be(key.Id);
    }

    [Fact]
    public async Task Given_A_Caller_That_Leaves_The_Record_Says_Cancelled()
    {
        // Arrange
        var key = await IssueKeyAsync();
        var name = key.Id.ToString();
        var url = RecordedEndpoints.Waiting.Replace("{name}", name);
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        using var client = Host.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", key.Secret.Reveal());

        // Act
        var call = client.GetAsync(url, leaving.Token);
        var id = await WaitingCalls
            .Of(name)
            .Task
            .WaitAsync(Ct);

        await leaving.CancelAsync();
        var left = await Record.ExceptionAsync(() => call);
        var record = await Host.WaitForRecordAsync(id, Ct);

        // Assert
        left.Should().BeAssignableTo<OperationCanceledException>();
        record.Outcome.Should().Be(RequestOutcome.Cancelled);
        record.ErrorCode.Should().BeNull();
    }

    [Fact]
    public async Task Given_Work_Within_Another_Call_Only_The_Call_Is_Recorded()
    {
        // Arrange
        var key = await IssueKeyAsync();

        // Act
        var result = await GetAsync(key, RecordedEndpoints.Nesting);
        var record = await RecordOfAsync(result);

        // Assert
        var inner = Guid.Parse((await result.ReadAsTextAsync()).Trim('"'));
        record.Kind.Should().Be(RequestKind.Search);
        record.ProxyBytes.Should().Be(RecordedEndpoints.NestedBytes);
        inner.Should().NotBe(record.Id);
        (await Host.FindRecordAsync(inner, Ct)).Should().BeNull();
    }

    [Fact]
    public async Task Given_No_Valid_Key_Or_An_Endpoint_That_Does_Not_Ask_Nothing_Is_Recorded()
    {
        // Arrange
        var key = await IssueKeyAsync();

        // Act
        var refused = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(RecordedEndpoints.Failing);
            scenario.StatusCodeShouldBe(401);
        });

        var unrecorded = await GetAsync(key, RecordedEndpoints.Unrecorded);
        var recorded = await GetAsync(key, RecordedEndpoints.Failing);
        await RecordOfAsync(recorded);

        // Assert
        (await Host.FindRecordAsync(refused.RequestId, Ct)).Should().BeNull();
        (await Host.FindRecordAsync(unrecorded.RequestId, Ct)).Should().BeNull();
    }

    [Fact]
    public async Task Given_Work_Outside_A_Call_It_Leaves_A_Record_Of_Its_Own()
    {
        // Arrange
        var attempt = new FetchAttempt(FetchRung.Http, AttemptOutcome.Ok, null, 200, TimeSpan.FromMilliseconds(12));
        var fetch = new RequestFetch(200, FetchRung.Http, "miss", [attempt]);

        // Act
        var id = await Log.RecordAsync(RequestKind.JobPage, Job, entry =>
        {
            entry.Fetched(fetch);
            entry.Succeed([]);

            return Task.FromResult(entry.Id);
        });

        var record = await Host.WaitForRecordAsync(id, Ct);

        // Assert
        record.Kind.Should().Be(RequestKind.JobPage);
        record.CallerKind.Should().Be(CallerKind.Job);
        record.Fetch.Should().BeEquivalentTo(fetch);
    }

    [Fact]
    public async Task Given_Work_Outside_A_Call_That_Fails_The_Failure_Is_Recorded_And_Passed_On()
    {
        // Arrange
        var id = Guid.Empty;

        Func<Task> work = () => Log.RecordAsync<string>(RequestKind.Scrape, Member, entry =>
        {
            id = entry.Id;
            throw new CrawlstoneException(new CrawlstoneError(ErrorCode.TooLarge, "Too large."));
        });

        // Act
        var failure = await Record.ExceptionAsync(work);
        var record = await Host.WaitForRecordAsync(id, Ct);

        // Assert
        failure.Should().BeOfType<CrawlstoneException>();
        record.Outcome.Should().Be(RequestOutcome.Failed);
        record.ErrorCode.Should().Be("too_large");
    }

    [Fact]
    public async Task Given_A_Fetch_That_Got_No_Page_Its_Attempts_Are_Recorded()
    {
        // Arrange
        var id = Guid.Empty;
        var attempt = new FetchAttempt(FetchRung.ProxyHttp, AttemptOutcome.Failed, "Down.", null, TimeSpan.Zero);
        var cause = new CrawlstoneException(new CrawlstoneError(ErrorCode.ConnectionFailed, "Down."));

        Func<Task> work = () => Log.RecordAsync<string>(RequestKind.Scrape, Member, entry =>
        {
            id = entry.Id;
            throw new FetchException(cause, [attempt]);
        });

        // Act
        await Record.ExceptionAsync(work);
        var record = await Host.WaitForRecordAsync(id, Ct);

        // Assert
        record.ErrorCode.Should().Be("connection_failed");
        record.Fetch.Should().BeEquivalentTo(new RequestFetch(null, null, null, [attempt]));
    }
}
