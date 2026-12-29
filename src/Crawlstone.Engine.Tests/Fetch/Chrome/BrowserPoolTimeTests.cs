using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.Time.Testing;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Tests.Fetch.Chrome;

// The limits of the pool, on a time that moves only as a test says
public class BrowserPoolTimeTests : BrowserPoolTestBase
{
    // What one request can ask for at most
    private static readonly TimeSpan LongestRequest = TimeSpan.FromMinutes(5);

    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(20);

    private readonly FakeTimeProvider _time = new();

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
    public async Task Given_A_Chrome_That_Falls_Silent_As_It_Starts_The_Next_Page_Gets_Another()
    {
        // Arrange
        using var chrome = ScriptedChrome.SilentOnce(TestChrome.Path);
        var pool = PoolWith(chrome.Path);
        var first = pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);
        var lease = () => first;

        // Act
        await PassUntilAsync(first);
        using var second = await pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);
        var isLost = second.IsLost;
        await pool.StopAsync(Ct);

        // Assert
        isLost.Should().BeFalse();
        await lease.Assert.FailsWithAsync(ErrorCode.Internal);
    }

    // The limit begins somewhere on the way, once Chrome runs
    private async Task PassUntilAsync(Task end)
    {
        var start = TimeProvider.System.GetTimestamp();

        while (!end.IsCompleted && TimeProvider.System.GetElapsedTime(start) < Timeouts.Fetch)
        {
            _time.Advance(TimeSpan.FromSeconds(1));
            await Task.Delay(Moment, TimeProvider.System, Ct);
        }

        end.IsCompleted.Should().BeTrue();
    }
}
