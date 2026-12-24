using System.Reflection;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Fetching.Browsing;
using Crawlstone.Engine.Tests.Features.Fetching.Support;
using Microsoft.Extensions.Time.Testing;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Tests.Features.Fetching.Browsing;

// A page on its way to another one, whose time to come is over
public class PageRecallTests : UnitTestBase
{
    private static readonly Uri Home = new("https://shop.example/");

    private static readonly Uri Next = new("https://shop.example/next");

    private readonly FakeTimeProvider _time = new();

    private readonly PageWay _way = new(Home, _ => false);

    public PageRecallTests()
    {
        _way.Begin("home", Home);
        _way.TryLeave("home", Home, out _);
        _way.Arrive("home", Home);
        _way.Begin("next", Next);
        _way.TryLeave("next", Next, out _);
    }

    [Fact]
    public async Task Given_A_Next_Page_That_Does_Not_Come_The_One_Before_It_Is_Called_Back()
    {
        // Act
        var recall = await RecallAsync(() => { });

        // Assert
        recall.HasStopped.Should().BeTrue();
        recall.HasCutShort.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Next_Page_That_Comes_Just_Before_The_Stop_It_Is_Not_Told_As_The_One_Before()
    {
        // Act
        var recall = await RecallAsync(() => _way.Arrive("next", Next));

        // Assert
        recall.HasStopped.Should().BeFalse();
        recall.HasCutShort.Should().BeTrue();
    }

    private async Task<PageRecall> RecallAsync(Action onStop)
    {
        var clock = new NetworkClock(_time);
        var session = new StoppableSession(onStop);
        using var patience = new CancellationTokenSource(Timeouts.Tracked, TimeProvider.System);
        using var watching = CancellationTokenSource.CreateLinkedTokenSource(Ct, patience.Token);
        var recall = new PageRecall(
            DispatchProxy.Create<IPage, OpenPage>(), _way, new ActionBounds(_way),
            new PagePatience(TimeSpan.FromSeconds(1), clock), session, clock);

        var watch = recall.WatchAsync(watching.Token);

        while (!session.Stopped.IsCompleted)
        {
            watching.Token.ThrowIfCancellationRequested();
            _time.Advance(TimeSpan.FromMilliseconds(100));
        }

        await recall.Rest.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);
        await watching.CancelAsync();
        await Xunit.Record.ExceptionAsync(() => watch);

        return recall;
    }

    // Only asked whether it is closed
    public class OpenPage : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => false;
    }
}
