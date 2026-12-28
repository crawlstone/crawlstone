using System.Text.Json;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Callers;

namespace Crawlstone.Engine.Tests.Activity.Log;

public class RequestEntryTests : UnitTestBase
{
    private const int MaxOptionsLength = 16 * 1_024;

    private static readonly string Token = new('t', 43);

    private static readonly string FileUrl = $"https://crawlstone.example/files/{Token}";

    private readonly RequestEntry _entry = new(Guid.CreateVersion7(Start), Start);

    private static DateTimeOffset Start => new(2026, 11, 2, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Given_A_Timeout_Told_In_Other_Words_The_Attempts_Of_Its_Cause_Are_Kept()
    {
        // Arrange
        var attempt = new FetchAttempt(FetchRung.Http, AttemptOutcome.Failed, "No answer", null, TimeSpan.Zero);
        var cause = new FetchException(new(new CrawlstoneError(ErrorCode.Timeout, "No page")), [attempt]);
        var timeout = new CrawlstoneException(new CrawlstoneError(ErrorCode.Timeout, "The page was not ready"), cause);

        // Act
        _entry.Fail(timeout);
        var record = RecordOf(_entry);

        // Assert
        record.ErrorMessage.Should().Be("The page was not ready");
        record.Fetch.Should().NotBeNull();
        record.Fetch!.Attempts.Should().Equal(attempt);
    }

    [Fact]
    public void Given_Options_With_The_Link_Of_A_File_The_Token_Alone_Is_Left_Out()
    {
        // Arrange
        var options = JsonSerializer.Serialize(new { prompt = FileUrl, mode = "auto" });

        // Act
        var logged = OptionsOf(options);

        // Assert
        logged.Should().Be(options.Replace(Token, "redacted"));
    }

    [Fact]
    public void Given_Options_Over_The_Limit_Only_Through_A_Token_They_Are_Kept()
    {
        // Arrange
        var padding = new string('p', MaxOptionsLength - 80);
        var options = JsonSerializer.Serialize(new { file = FileUrl, padding });

        // Act
        var logged = OptionsOf(options);

        // Assert
        options.Length.Should().BeGreaterThan(MaxOptionsLength);
        logged.Should().EndWith("p\"}");
    }

    [Fact]
    public void Given_A_Search_For_A_Url_With_Secrets_The_Target_Keeps_Neither()
    {
        // Arrange
        _entry.DescribeSearch("https://anna:hunter2@shop.example/a?page=2&api_key=s3cr3t fence", "{}");

        // Act
        var record = RecordOf(_entry);

        // Assert
        record.Target.Should().Be("https://shop.example/a?page=2&api_key=redacted fence");
        record.Host.Should().BeNull();
    }

    [Fact]
    public void Given_Options_With_The_Secrets_Of_A_Url_They_Are_Left_Out()
    {
        // Arrange
        var options = JsonSerializer.Serialize(new { url = "https://anna:hunter2@shop.example/?a=1&token=s3cr3t" });

        // Act
        var logged = OptionsOf(options);

        // Assert
        logged.Should().NotContain("hunter2");
        logged.Should().NotContain("s3cr3t");
        logged.Should().Contain("shop.example");
    }

    [Fact]
    public void Given_An_Attempt_Whose_Reason_Quotes_A_Secret_It_Is_Left_Out()
    {
        // Arrange
        var attempt = new FetchAttempt(
            FetchRung.Http, AttemptOutcome.Failed, "No answer from https://a:b@shop.example/", null, TimeSpan.Zero);

        _entry.Fetched(new RequestFetch(null, null, null, [attempt]));

        // Act
        var record = RecordOf(_entry);

        // Assert
        record.Fetch!.Attempts[0].Reason.Should().Be("No answer from https://shop.example/");
    }

    private static RequestRecord RecordOf(RequestEntry entry) =>
        entry.ToRecord(RequestKind.Scrape, new Caller(CallerKind.User, null, "Anna Gruber"), TimeSpan.Zero);

    private string? OptionsOf(string options)
    {
        _entry.Describe(new Uri("https://shop.example/a"), options);

        return RecordOf(_entry).Options;
    }
}
