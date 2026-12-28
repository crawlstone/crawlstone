using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Tests.Components.Playground.Support;

namespace Crawlstone.Tests.Components.Playground;

// What the result side shows while a run is under way and once it ended badly
public class RunStateTests : PlaygroundPageTestBase
{
    [Fact]
    public async Task Given_A_Run_It_Shows_What_It_Does_And_For_How_Long()
    {
        // Arrange
        var cut = await StartScrapeAsync();

        // Act
        Clock.Advance(TimeSpan.FromSeconds(3));

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".outcome-status").TextContent.Should().Contain("3 s"));
        cut.Find(".outcome-doing").TextContent.Should().Be("Getting the page");
        cut.Find(".outcome").GetAttribute("aria-busy").Should().Be("true");
    }

    [Fact]
    public async Task Given_Cancel_It_Says_So_At_Once_And_Stops_The_Scrape()
    {
        // Arrange
        var cut = await StartScrapeAsync();

        // Act
        await cut.Find(".bar-cancel").ClickAsync();

        // Assert
        cut.Find(".outcome-cancelled").TextContent.Should().StartWith("Cancelled after");
        cut.FindAll(".bar-cancel").Should().BeEmpty();
        await Scraper.Cancelled.WaitAsync(Timeouts.Render, TimeProvider.System, Ct);
    }

    [Fact]
    public async Task Given_A_Cancelled_Scrape_That_Does_Not_Stop_The_Next_One_Starts()
    {
        // Arrange
        Scraper.IsDeaf = true;
        var cut = RenderPage($"?url={Uri.EscapeDataString(Playground.Address)}");
        var first = cut.Find("form.bar").SubmitAsync();
        await cut.Find(".bar-cancel").ClickAsync();
        await first.WaitAsync(Timeouts.Render, TimeProvider.System, Ct);

        // Act
        _ = cut.Find("form.bar").SubmitAsync();

        // Assert
        await cut.WaitForElementAsync(".bar-cancel");
    }

    [Fact]
    public async Task Given_Cancel_After_Minutes_It_Says_How_Long_As_A_Person_Does()
    {
        // Arrange
        var cut = await StartScrapeAsync();
        Clock.Advance(TimeSpan.FromSeconds(192));

        // Act
        await cut.Find(".bar-cancel").ClickAsync();

        // Assert
        cut.Find(".outcome-cancelled").TextContent.Should().Contain("Cancelled after 3 min 12 s.");
    }

    [Fact]
    public async Task Given_Actions_A_Cancelled_Run_Says_That_Their_Effect_Stays()
    {
        // Arrange
        var actions = Uri.EscapeDataString("""[{"type":"press","key":"Enter"}]""");
        var cut = await StartScrapeAsync($"&actions={actions}");

        // Act
        await cut.Find(".bar-cancel").ClickAsync();

        // Assert
        cut.Find(".outcome-cancelled").TextContent.Should().Contain("What the actions had done on the site");
    }

    [Theory]
    [InlineData(ErrorCode.Timeout, "Raise the timeout")]
    [InlineData(ErrorCode.PaymentRequired, "once the payment is settled")]
    [InlineData(ErrorCode.DnsFailed, "Check the address")]
    [InlineData(ErrorCode.TlsFailed, "Accept any certificate")]
    [InlineData(ErrorCode.ConnectionFailed, "Try again later")]
    [InlineData(ErrorCode.NotCached, "Skip the cache")]
    [InlineData(ErrorCode.RobotsDenied, "robots.txt in its configuration")]
    public async Task Given_A_Failure_It_Says_What_Happened_And_What_To_Do(ErrorCode code, string advice)
    {
        // Act
        var cut = await FailAsync(new CrawlstoneException(new CrawlstoneError(code, Playground.Text)));

        // Assert
        cut.Find(".problem p").TextContent.Should().Be($"{Playground.Text}.");
        cut.Find(".problem").TextContent.Should().Contain(advice);
        cut.Find(".problem").GetAttribute("role").Should().Be("alert");
    }

    [Fact]
    public async Task Given_Actions_A_Failure_Says_That_Trying_Again_Repeats_Them()
    {
        // Arrange
        var actions = Uri.EscapeDataString("""[{"type":"press","key":"Enter"}]""");

        // Act
        var cut = await FailAsync(
            new CrawlstoneException(new CrawlstoneError(ErrorCode.Timeout, Playground.Text)), $"&actions={actions}");

        // Assert
        cut.Find(".problem").TextContent.Should().Contain("runs the actions once more");
    }

    [Fact]
    public async Task Given_A_Failure_Try_Again_Runs_The_Same_Request()
    {
        // Arrange
        var cut = await FailAsync(new CrawlstoneException(new CrawlstoneError(ErrorCode.Timeout, Playground.Text)));

        // Act
        await cut.Button("Try again").ClickAsync();

        // Assert
        Scraper.Asked.Should().HaveCount(2);
        Scraper.Asked[1].Request.Url.Should().Be(Scraper.Asked[0].Request.Url);
    }

    [Theory]
    [InlineData("actions[0] (click `#a`) failed", "Step 1, Click (“#a”) failed.")]
    [InlineData("It happened during actions[1] (script).", "It happened during step 2, Run a script.")]
    [InlineData("actions[2] (wait `.b`) timed out.", "Step 3, Wait for an element (“.b”) timed out.")]
    [InlineData("actions[0]: `press` needs a key.", "Step 1: “press” needs a key.")]
    public async Task Given_A_Failed_Action_It_Is_Named_As_In_The_List(string message, string shown)
    {
        // Act
        var cut = await FailAsync(new CrawlstoneException(new CrawlstoneError(ErrorCode.Unprocessable, message)));

        // Assert
        cut.Find(".problem p").TextContent.Should().Be(shown);
    }

    [Fact]
    public async Task Given_An_Unexpected_Failure_Its_Own_Words_Stay_In_The_Log()
    {
        // Act
        var cut = await FailAsync(new InvalidOperationException(Playground.Secret));

        // Assert
        cut.Markup.Should().NotContain(Playground.Secret);
        cut.Find(".problem h2").TextContent.Should().Be("Internal error");
    }

    [Fact]
    public async Task Given_A_Failed_Fetch_It_Shows_The_Attempts()
    {
        // Arrange
        var cause = new CrawlstoneException(new CrawlstoneError(ErrorCode.ConnectionFailed, Playground.Text));
        var direct = new FetchAttempt(FetchRung.Http, AttemptOutcome.Blocked, "A challenge", 403, TimeSpan.FromSeconds(1));
        var browser = new FetchAttempt(FetchRung.Browser, AttemptOutcome.Failed, "It hung", null, TimeSpan.FromSeconds(2));

        // Act
        var cut = await FailAsync(new FetchException(cause, [direct, browser]));

        // Assert
        cut.FindAll(".attempts li").Should().HaveCount(2);
        cut.FindAll(".attempts li")[0].TextContent.Should().Contain("A challenge.");
    }

    [Fact]
    public async Task Given_A_Refused_Option_The_Message_Stands_At_Its_Field_Which_Opens()
    {
        // Arrange
        var error = new CrawlstoneError(ErrorCode.InvalidRequest, Playground.Text)
        {
            Details = new Dictionary<string, string[]>
            {
                ["request.country"] = [Playground.Text]
            }
        };

        // Act
        var cut = await FailAsync(new CrawlstoneException(error));

        // Assert
        await cut.WaitForAssertionAsync(
            () => cut.Find(".composer-options .form-field-error").TextContent.Trim().Should().Be($"{Playground.Text}."));
        await cut.WaitForAssertionAsync(() => FocusedLast.Should().Be(".pane [aria-invalid=\"true\"]"));
    }
}
