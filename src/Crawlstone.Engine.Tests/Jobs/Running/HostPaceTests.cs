using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Jobs.Running;
using Crawlstone.Engine.Tests.Jobs.Support;

namespace Crawlstone.Engine.Tests.Jobs.Running;

public class HostPaceTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    private static readonly RequestOptions Request = new();

    private HostPace Pace => Service<HostPace>();

    private NetworkClock Network => Service<NetworkClock>();

    [Fact]
    public async Task Given_A_Host_Without_A_Delay_Nobody_Waits()
    {
        // Arrange
        var url = Fixture.Site.NewHost().Url("/");

        // Act
        using var first = await Pace.EnterAsync(url, Request, Ct);
        using var second = await Pace.EnterAsync(url, Request, Ct);

        // Assert
        first.Should().BeNull();
        second.Should().BeNull();
    }

    [Fact]
    public async Task Given_A_Slow_Host_The_Next_Page_Comes_A_Gap_After_The_End_Of_The_Last()
    {
        // Arrange
        var url = NewSlowUrl();
        var first = await Pace.EnterAsync(url, Request, Ct);
        var second = Pace.EnterAsync(url, Request, Ct);
        var third = Pace.EnterAsync(url, Request, Ct);

        // Act
        var end = Network.Now;
        first!.Dispose();
        first.Dispose();
        using var next = await second.WaitAsync(Ct);
        var gap = Network.Since(end);

        // Assert
        third.IsCompleted.Should().BeFalse();
        gap.Should().BeGreaterThanOrEqualTo(TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task Given_A_Turn_That_Asked_The_Host_For_Nothing_The_Next_Page_Waits_No_Gap_For_It()
    {
        // Arrange
        var url = Fixture.Site
            .NewHost()
            .Robots("User-agent: *\nCrawl-delay: 30")
            .Url("/");
        var turns = Enumerable
            .Range(0, 5)
            .Select(_ => Pace.EnterAsync(url, Request, Ct))
            .ToList();
        var start = Network.Now;

        // Act
        foreach (var turn in turns)
        {
            var held = await turn.WaitAsync(Ct);
            held!.ReturnUnused();
            held.Dispose();
        }

        // Assert
        Network.Since(start).Should().BeLessThan(TimeSpan.FromSeconds(30));
    }

    [Fact]
    public async Task Given_Pages_That_Give_Up_While_They_Wait_The_Next_One_Has_The_Turn()
    {
        // Arrange
        var url = NewSlowUrl();
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var first = await Pace.EnterAsync(url, Request, Ct);
        var resting = Pace.EnterAsync(url, Request, leaving.Token);
        var waiting = Pace.EnterAsync(url, Request, leaving.Token);
        var next = Pace.EnterAsync(url, Request, Ct);

        // Act
        first!.Dispose();
        await leaving.CancelAsync();
        using var turn = await next.WaitAsync(Ct);

        // Assert
        turn.Should().NotBeNull();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => resting);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting);
    }

    private Uri NewSlowUrl() =>
        Fixture.Site
            .NewHost()
            .Robots("User-agent: *\nCrawl-delay: 1")
            .Url("/");
}
