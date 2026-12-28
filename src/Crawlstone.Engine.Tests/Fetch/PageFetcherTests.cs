using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Politeness;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Fetch;

public class PageFetcherTests(FetchingFixture fixture) : FetchingTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Page_It_Comes_Back_Judged()
    {
        // Arrange
        var url = Site.NewHost().Answer("/article", SiteAnswers.Html(Pages.Page)).Url("/article?page=2");

        // Act
        var outcome = await Fetcher.FetchAsync(PageAt(url), Ct);

        // Assert
        TextOf(outcome).Should().Be(Pages.Page);
        outcome.Rung.Should().Be(FetchRung.Http);
        outcome.Page.FinalUrl.Should().Be(url);
        outcome.Page.StatusCode.Should().Be(200);
        outcome.Page.IsRendered.Should().BeFalse();
        outcome.Page.ContentType.Should().Be("text/html; charset=utf-8");

        outcome.Attempts.Should().ContainSingle();
        outcome.Attempts[0].Outcome.Should().Be(AttemptOutcome.Ok);
        outcome.Attempts[0].StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task Given_A_Refusing_Site_Its_Page_Comes_Back_As_Blocked()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html("<title>Just a moment...</title>", 403));

        // Act
        var outcome = await Fetcher.FetchAsync(PageAt(host.Url("/")), Ct);

        // Assert
        outcome.Page.StatusCode.Should().Be(403);
        outcome.Attempts.Should().ContainSingle();
        outcome.Attempts[0].Outcome.Should().Be(AttemptOutcome.Blocked);
        outcome.Attempts[0].Reason.Should().Be("Refused by Cloudflare");
    }

    [Theory]
    [InlineData(200)]
    [InlineData(204)]
    public async Task Given_An_Answer_Without_A_Body_The_Page_Is_Empty(int status)
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Status(status));

        // Act
        var outcome = await Fetcher.FetchAsync(PageAt(host.Url("/")), Ct);

        // Assert
        outcome.Page.Body.Should().BeEmpty();
        outcome.Attempts[0].Outcome.Should().Be(AttemptOutcome.Empty);
    }

    [Fact]
    public async Task Given_A_Page_Only_A_Script_Fills_The_Attempt_Says_So()
    {
        // Arrange
        const string shell = "<div id=\"root\"></div><script src=\"/a.js\"></script>";
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(shell));

        // Act
        var outcome = await Fetcher.FetchAsync(PageAt(host.Url("/")), Ct);

        // Assert
        outcome.Attempts[0].Outcome.Should().Be(AttemptOutcome.Empty);
        outcome.Attempts[0].Reason.Should().Contain("script");
    }

    [Fact]
    public async Task Given_A_Site_That_Asks_To_Wait_A_Second_It_Is_Asked_Again_After_It()
    {
        // Arrange
        var busy = SiteAnswers.Status(429).With("Retry-After", "1");
        var host = Site.NewHost().Answer("/", SiteAnswers.InTurn(busy, SiteAnswers.Html(Pages.Page)));

        // Act
        var outcome = await Fetcher.FetchAsync(PageAt(host.Url("/")), Ct);
        var visits = host.Requests.Where(request => request.Path == "/").ToList();
        var apart = TimeProvider.System.GetElapsedTime(visits[0].At, visits[1].At);

        // Assert
        TextOf(outcome).Should().Be(Pages.Page);
        outcome.Attempts.Select(attempt => attempt.Outcome).Should().Equal(AttemptOutcome.Blocked, AttemptOutcome.Ok);
        apart.Should().BeGreaterThan(TimeSpan.FromSeconds(0.95));
    }

    [Fact]
    public async Task Given_A_Site_That_Keeps_Asking_To_Wait_It_Is_Asked_Twice()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Status(429).With("Retry-After", "0"));

        // Act
        var outcome = await Fetcher.FetchAsync(PageAt(host.Url("/")), Ct);

        // Assert
        host.Paths.Should().Equal("/robots.txt", "/", "/");
        outcome.Page.StatusCode.Should().Be(429);
        outcome.Attempts.Should().HaveCount(2);
    }

    [Theory]
    [InlineData("11")]
    [InlineData("soon")]
    public async Task Given_A_Site_That_Names_No_Short_Wait_It_Is_Asked_Once(string retryAfter)
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Status(429).With("Retry-After", retryAfter));

        // Act
        var outcome = await Fetcher.FetchAsync(PageAt(host.Url("/")), Ct);

        // Assert
        host.Paths.Should().Equal("/robots.txt", "/");
        outcome.Attempts.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_No_Time_Left_For_The_Wait_The_Refusal_Comes_Back()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Status(429).With("Retry-After", "10"));
        var request = PageAt(host.Url("/")) with
        {
            Timeout = TimeSpan.FromSeconds(5)
        };

        // Act
        var outcome = await Fetcher.FetchAsync(request, Ct);

        // Assert
        outcome.Attempts.Should().ContainSingle();
        outcome.Page.StatusCode.Should().Be(429);
    }

    [Theory]
    [InlineData(429)]
    [InlineData(503)]
    public async Task Given_A_Site_That_Asks_For_A_Long_Wait_The_Next_Page_Waits_Too(int status)
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/busy", SiteAnswers.Status(status).With("Retry-After", "30"))
            .Answer("/next", SiteAnswers.Html(Pages.Page));

        await Fetcher.FetchAsync(PageAt(host.Url("/busy")), Ct);
        var next = PageAt(host.Url("/next")) with
        {
            Timeout = Timeouts.ShortFetch
        };

        // Act
        await Fetching(next).Assert.FailsWithAsync(ErrorCode.Timeout);

        // Assert
        host.Paths.Should().NotContain("/next");
    }

    [Fact]
    public async Task Given_A_Site_That_Never_Answers_The_Timeout_Ends_It()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var host = Site.NewHost().Answer("/", SiteAnswers.Held(gate.Task, SiteAnswers.Html(Pages.Page)));
        var request = PageAt(host.Url("/")) with
        {
            Timeout = Timeouts.ShortFetch
        };

        // Act
        var error = await Fetching(request).Assert.FailsWithAsync(ErrorCode.Timeout);

        // Assert
        error.Message.Should().Be("The page did not arrive within 0.5 seconds");
    }

    [Theory]
    [InlineData(100)]
    [InlineData(1_000)]
    public async Task Given_An_Attempt_That_Begins_Late_The_Error_Tells_The_Time_Of_The_Whole_Fetch(int goneMs)
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var host = Site.NewHost().Answer("/", SiteAnswers.Held(gate.Task, SiteAnswers.Html(Pages.Page)));
        var clock = new NetworkClock(new HurriedClock(TimeSpan.FromMilliseconds(goneMs)));
        var fetcher = ActivatorUtilities.CreateInstance<PageFetcher>(Host.Services, clock);
        var request = PageAt(host.Url("/")) with
        {
            Timeout = Timeouts.ShortFetch
        };

        // Act
        var fetch = () => fetcher.FetchAsync(request, Ct) as Task;
        var error = await fetch.Assert.FailsWithAsync(ErrorCode.Timeout);

        // Assert
        error.Message.Should().Be("The page did not arrive within 0.5 seconds");
    }

    [Fact]
    public async Task Given_A_Page_That_Stops_Halfway_The_Timeout_Covers_The_Body_Too()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var host = Site.NewHost().Answer("/", SiteAnswers.Stalled(gate.Task));
        var request = PageAt(host.Url("/")) with
        {
            Timeout = Timeouts.ShortFetch
        };

        // Act & Assert
        await Fetching(request).Assert.FailsWithAsync(ErrorCode.Timeout);
    }

    [Fact]
    public async Task Given_No_Free_Place_At_The_Host_The_Timeout_Covers_The_Wait_Too()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var gate = Host.Services.GetRequiredService<HostGate>();
        var entering = Enumerable
            .Range(0, 4)
            .Select(_ => gate.EnterAsync(host.Name, TimeSpan.Zero, Ct));

        var taken = await Task.WhenAll(entering);
        var request = PageAt(host.Url("/")) with
        {
            Timeout = Timeouts.ShortFetch
        };

        // Act
        await Fetching(request).Assert.FailsWithAsync(ErrorCode.Timeout);
        taken.ToList().ForEach(slot => slot.Dispose());
        var outcome = await Fetcher.FetchAsync(PageAt(host.Url("/")), Ct);

        // Assert
        host.Paths.Should().Equal("/robots.txt", "/");
        outcome.Attempts[0].Outcome.Should().Be(AttemptOutcome.Ok);
    }

    [Fact]
    public async Task Given_A_Caller_That_Gives_Up_The_Fetch_Is_Cancelled_And_No_Place_Stays_Taken()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var arrived = new SemaphoreSlim(0);
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html(Pages.Page))
            .Answer("/held", context =>
            {
                arrived.Release();
                return gate.Task.WaitAsync(context.RequestAborted);
            });

        // Act
        for (var visit = 0; visit < 5; visit++)
        {
            using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);
            var fetch = Fetcher.FetchAsync(PageAt(host.Url("/held")), leaving.Token);
            await arrived.WaitAsync(Ct);
            await leaving.CancelAsync();
            var give = () => fetch;
            await give.Should().ThrowAsync<OperationCanceledException>();
        }

        var outcome = await Fetcher.FetchAsync(PageAt(host.Url("/")), Ct);

        // Assert
        TextOf(outcome).Should().Be(Pages.Page);
    }

    [Theory]
    [InlineData(BrowserMode.Always, ProxyUse.Auto, ErrorCode.Unprocessable)]
    [InlineData(BrowserMode.Auto, ProxyUse.Always, ErrorCode.InvalidRequest)]
    public async Task Given_A_Need_No_Rung_Meets_Nothing_Is_Fetched(BrowserMode mode, ProxyUse proxy, ErrorCode code)
    {
        // Arrange
        var host = Site.NewHost();
        var needs = FetchNeeds.Plain with
        {
            Mode = mode
        };

        var request = PageAt(host.Url("/")) with
        {
            Needs = needs,
            Proxy = proxy
        };

        // Act
        await Fetching(request).Assert.FailsWithAsync(code);

        // Assert
        host.Requests.Should().BeEmpty();
    }
}
