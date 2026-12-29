using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Tests.Fetch.Chrome;

// The limits of the pool, on a time that moves only as a test says
public class BrowserPoolTimeTests : BrowserPoolTestBase
{
    // What one request can ask for at most
    private static readonly TimeSpan LongestRequest = TimeSpan.FromMinutes(5);

    private readonly WatchedTime _time = new();

    internal override NetworkClock Clock => field ??= new NetworkClock(_time);

    [Fact]
    public async Task Given_A_Page_That_Takes_As_Long_As_One_May_Its_Replaced_Chrome_Waits_For_It()
    {
        // Arrange
        Browser.CurrentValue.RecycleAfterPages = 1;
        var gate = new TaskCompletionSource();
        var host = Site.NewHost().Answer("/", SiteAnswers.Held(gate.Task, SiteAnswers.Html(Pages.Page)));
        using var old = await LeaseAsync();
        var loading = OpenAsync(old, host.Url("/"));
        (await LeaseAsync()).Dispose();

        // Act
        _time.Advance(LongestRequest);
        (await LeaseAsync()).Dispose();
        gate.SetResult();
        var response = await loading;

        // Assert
        response!.Status.Should().Be(200);
    }

    [Fact]
    public async Task Given_A_Replaced_Chrome_That_Hangs_It_Ends_Before_Its_Pages_Would()
    {
        // Arrange
        Browser.CurrentValue.RecycleAfterPages = 2;
        var closed = await LeaseAsync();
        using var open = await LeaseAsync();
        (await LeaseAsync()).Dispose();
        await FreezeAsync(closed);
        var end = EndOf(closed);

        // Act
        closed.Dispose();
        await AdvanceUntilAsync(end, TimeSpan.FromMinutes(3));

        // Assert
        end.IsCompleted.Should().BeTrue();
    }

    // In steps, since each limit starts only once the one before it has passed
    private async Task AdvanceUntilAsync(Task end, TimeSpan most)
    {
        var step = TimeSpan.FromSeconds(5);
        var pause = TimeSpan.FromMilliseconds(100);

        for (var passed = TimeSpan.Zero; passed < most && !end.IsCompleted; passed += step)
        {
            _time.Advance(step);
            await Record.ExceptionAsync(() => end.WaitAsync(pause, TimeProvider.System, Ct));
        }
    }

    [Fact]
    public async Task Given_A_Chrome_That_Falls_Silent_As_It_Starts_The_Next_Page_Gets_Another()
    {
        // Arrange
        using var chrome = ScriptedChrome.SilentOnce(TestChrome.Path);
        var pool = PoolWith(chrome.Path);
        var isAsked = _time.WaitBeginsAsync();
        var first = pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);
        var lease = () => first.WaitAsync(Timeouts.Render, TimeProvider.System, Ct);

        // Act
        await isAsked.WaitAsync(Timeouts.Fetch, TimeProvider.System, Ct);
        var isEnding = _time.WaitBeginsAsync();
        _time.Advance(LongestRequest);
        await isEnding.WaitAsync(Timeouts.Fetch, TimeProvider.System, Ct);
        _time.Advance(LongestRequest);
        await lease.Assert.FailsWithAsync(ErrorCode.Internal);
        using var second = await pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);
        var isLost = second.IsLost;
        await pool.StopAsync(Ct);

        // Assert
        isLost.Should().BeFalse();
    }
}
