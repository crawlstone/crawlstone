using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Fetching.Browsing;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Features.Fetching.Browsing;

public sealed class PagePatienceTests : UnitTestBase, IDisposable
{
    private readonly FakeTimeProvider _time = new();

    private readonly PagePatience _patience;

    private readonly Deadline _action;

    public PagePatienceTests()
    {
        var clock = new NetworkClock(_time);
        _patience = new PagePatience(TimeSpan.FromSeconds(60), clock);
        _action = new Deadline(TimeSpan.FromSeconds(30), clock, Ct);
    }

    [Theory]
    [InlineData(29, false)]
    [InlineData(30, true)]
    public void Given_A_Next_Page_It_Has_Half_Of_The_Time(int seconds, bool expected)
    {
        // Act
        var hasEnded = HasEndedAfter(seconds);

        // Assert
        hasEnded.Should().Be(expected);
    }

    [Theory]
    [InlineData(35, false)]
    [InlineData(47, false)]
    [InlineData(48, true)]
    public void Given_An_Element_The_Caller_Waits_For_The_Next_Page_Has_Longer(int seconds, bool expected)
    {
        // Arrange
        _patience.Pending = new CallerWaits(HasSelector: true, Time: TimeSpan.Zero);

        // Act
        var hasEnded = HasEndedAfter(seconds);

        // Assert
        hasEnded.Should().Be(expected);
    }

    // Of 60 s: four fifths of what the waits leave for an element, elsewhere of what `waitForMs` alone does, or else half
    [Theory]
    [InlineData(false, true, 15, false)]
    [InlineData(false, true, 16, true)]
    [InlineData(true, true, 39, false)]
    [InlineData(true, true, 40, true)]
    [InlineData(true, false, 29, false)]
    [InlineData(true, false, 30, true)]
    public void Given_Actions_To_Come_Their_Waits_Count_Only_Where_They_Will_Run_And_Their_Element_Everywhere(
        bool isElsewhere, bool hasSelector, int seconds, bool expected)
    {
        // Arrange
        _patience.IsElsewhere = () => isElsewhere;
        _patience.Pending = new CallerWaits(HasSelector: false, TimeSpan.FromSeconds(10));
        _patience.PendingActions = new CallerWaits(hasSelector, TimeSpan.FromSeconds(30));

        // Act
        var hasEnded = HasEndedAfter(seconds);

        // Assert
        hasEnded.Should().Be(expected);
    }

    // Of 60 s: 32 s for the way to the other site, 40 of the 50 s left for the next one, 4 of the 25 s left for the way home
    [Theory]
    [InlineData(3, false)]
    [InlineData(4, true)]
    public void Given_A_Way_Over_Other_Sites_Only_The_Hops_At_Home_Leave_Room_For_The_Waits_Of_The_Actions(
        int seconds, bool expected)
    {
        // Arrange
        var isElsewhere = false;
        _patience.IsElsewhere = () => isElsewhere;
        _patience.PendingActions = new CallerWaits(HasSelector: true, TimeSpan.FromSeconds(20));

        // Act
        var hasEndedAtHome = HasEndedAfter(10);
        isElsewhere = true;
        var hasEndedElsewhere = HasEndedAfter(25);
        isElsewhere = false;
        var hasEndedOnTheWayHome = HasEndedAfter(seconds);

        // Assert
        hasEndedAtHome.Should().BeFalse();
        hasEndedElsewhere.Should().BeFalse();
        hasEndedOnTheWayHome.Should().Be(expected);
    }

    // Of 60 s: half, but no more than four fifths of what the wait leaves. One that can't be met leaves nothing, so the
    // page before it is read at once
    [Theory]
    [InlineData(true, 20, 31, false)]
    [InlineData(true, 20, 32, true)]
    [InlineData(false, 20, 29, false)]
    [InlineData(false, 20, 30, true)]
    [InlineData(false, 40, 15, false)]
    [InlineData(false, 40, 16, true)]
    [InlineData(true, 60, 0, true)]
    [InlineData(false, 60, 0, true)]
    [InlineData(false, 90, 0, true)]
    public void Given_A_Time_The_Caller_Has_Yet_To_Wait_The_Next_Page_Leaves_Room_For_It(
        bool hasSelector, int waitSeconds, int seconds, bool expected)
    {
        // Arrange
        _patience.Pending = new CallerWaits(hasSelector, TimeSpan.FromSeconds(waitSeconds));

        // Act
        var hasEnded = HasEndedAfter(seconds);

        // Assert
        hasEnded.Should().Be(expected);
    }

    [Theory]
    [InlineData(20, 30, 20)]
    [InlineData(40, 16, 10)]
    [InlineData(60, 0, 0)]
    public void Given_A_Time_The_Caller_Has_Yet_To_Wait_The_Page_That_Is_There_Leaves_Room_For_It(
        int waitSeconds, int elements, int rest)
    {
        // Act
        _patience.Pending = new CallerWaits(HasSelector: false, TimeSpan.FromSeconds(waitSeconds));

        // Assert
        _patience.Longest.Should().Be(TimeSpan.FromSeconds(rest));
        _patience.LongestForElements.Should().Be(TimeSpan.FromSeconds(elements));
    }

    [Theory]
    [InlineData(20, false)]
    [InlineData(23, false)]
    [InlineData(24, true)]
    public void Given_An_Action_The_Next_Page_Has_Most_Of_Its_Limit(int seconds, bool expected)
    {
        // Arrange
        _patience.KeepWithin(_action);

        // Act
        var hasEnded = HasEndedAfter(seconds);

        // Assert
        hasEnded.Should().Be(expected);
    }

    [Fact]
    public void Given_An_Action_The_Elements_Are_Waited_For_As_Long_As_Its_Limit_Allows()
    {
        // Arrange
        var before = _patience.LongestForElements;

        // Act
        _patience.KeepWithin(_action);

        // Assert
        before.Should().Be(TimeSpan.FromSeconds(30));
        _patience.IsShortOfAction.Should().BeTrue();
        _patience.LongestForElements.Should().Be(TimeSpan.FromSeconds(24));
    }

    [Fact]
    public void Given_Little_Time_Of_The_Request_No_Action_Has_More()
    {
        // Arrange
        _time.Advance(TimeSpan.FromSeconds(40));
        using var action = new Deadline(TimeSpan.FromSeconds(30), new NetworkClock(_time), Ct);

        // Act
        _patience.KeepWithin(action);

        // Assert
        _patience.IsShortOfAction.Should().BeFalse();
        _patience.LongestForElements.Should().Be(TimeSpan.FromSeconds(10));
    }

    public void Dispose() => _action.Dispose();

    private bool HasEndedAfter(int seconds)
    {
        var time = TimeSpan.FromSeconds(seconds);
        _time.Advance(time);

        return _patience.HasEnded(time);
    }
}
