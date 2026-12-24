using Crawlstone.Engine.Features.Fetching.Browsing;

namespace Crawlstone.Engine.Tests.Features.Fetching.Browsing;

public class PageWayTests : UnitTestBase
{
    private static readonly Uri Home = new("https://shop.example/");

    private static readonly Uri Login = new("https://login.example/");

    private static readonly Uri Third = new("https://third.example/");

    private readonly HashSet<Uri> _stayed = [];

    private readonly PageWay _way;

    public PageWayTests()
    {
        _way = new PageWay(Home, _stayed.Contains);
        Go("home", Home);
    }

    [Fact]
    public void Given_A_Page_On_Its_Way_To_Another_Site_By_Itself_It_Is_Not_At_Home()
    {
        // Act
        Leave("1", Third);

        // Assert
        _way.IsAtHome.Should().BeFalse();
        _way.IsLeaving.Should().BeFalse();
    }

    [Fact]
    public void Given_A_Way_Of_The_Page_Itself_It_Can_Be_Given_Up()
    {
        // Arrange
        Leave("1", Third);
        var trip = _way.Departure!;

        // Act
        var isGivenUp = _way.TryGiveUp(trip);

        // Assert
        isGivenUp.Should().BeTrue();
        _way.Departure.Should().BeNull();
        _way.IsAtHome.Should().BeTrue();
    }

    [Fact]
    public void Given_A_Way_Of_The_Caller_It_Is_Not_Given_Up()
    {
        // Arrange
        _way.Listen();
        _way.Lead(Third.AbsoluteUri);
        Leave("1", Third);
        var trip = _way.Departure!;

        // Act
        var isGivenUp = _way.TryGiveUp(trip);

        // Assert
        isGivenUp.Should().BeFalse();
        _way.Departure.Should().Be(trip);
    }

    [Fact]
    public void Given_A_Way_That_Is_Over_Another_One_Is_Not_Given_Up_For_It()
    {
        // Arrange
        Leave("1", Third);
        var trip = _way.Departure!;
        _way.Arrive("1", Third);
        Leave("2", Home);

        // Act
        var isGivenUp = _way.TryGiveUp(trip);

        // Assert
        isGivenUp.Should().BeFalse();
        _way.Departure!.Address.Should().Be(Home);
    }

    [Fact]
    public void Given_Several_Refreshes_The_First_Is_Remembered()
    {
        // Arrange
        _way.Refresh();
        Go("next", Home);

        // Act
        _way.Refresh();

        // Assert
        _way.FirstRefresh.Should().Be(1);
        _way.Arrivals.Should().Be(2);
    }

    [Fact]
    public void Given_Five_Refreshes_At_Once_In_A_Row_The_Sixth_Is_One_Too_Many()
    {
        // Act
        var answers = RefreshInTurn(6);

        // Assert
        _way.IsEndless.Should().BeTrue();
        answers.Should().Equal(true, true, true, true, true, false);
    }

    [Fact]
    public void Given_A_Refresh_One_Too_Many_The_Next_Page_Is_Not_Endless()
    {
        // Arrange
        RefreshInTurn(6);

        // Act
        Go("next", Home);

        // Assert
        _way.IsEndless.Should().BeFalse();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Given_Another_Page_The_Refreshes_Count_Anew_Only_Behind_An_Action(bool isLed)
    {
        // Arrange
        RefreshInTurn(5);
        _way.Listen();
        if (isLed) _way.Lead(Third.AbsoluteUri);
        Go("next", Third);

        // Act
        var answers = RefreshInTurn(1);

        // Assert
        answers.Should().Equal(isLed);
    }

    [Fact]
    public void Given_Too_Many_Refreshes_The_Way_Of_An_Action_To_The_Same_Address_Is_Free()
    {
        // Arrange
        RefreshInTurn(5);
        _way.RefreshAtOnce(Home.AbsoluteUri);
        _way.Listen();
        _way.Lead(Home.AbsoluteUri);

        // Act
        var mayAsk = _way.MayAskFor(Home);

        // Assert
        mayAsk.Should().BeTrue();
        _way.IsEndless.Should().BeFalse();
    }

    [Fact]
    public void Given_A_Way_That_Brought_Nothing_The_Page_Is_At_Home()
    {
        // Arrange
        _stayed.Add(Third);

        // Act
        Leave("1", Third);

        // Assert
        _way.IsAtHome.Should().BeTrue();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Given_A_Way_Home_From_Another_Site_The_Page_Is_Elsewhere_Again_Once_It_Brought_Nothing(bool hasStayed)
    {
        // Arrange
        Go("1", Third);
        var before = _way.IsElsewhere;

        // Act
        Leave("2", Home);
        if (hasStayed) _stayed.Add(Home);

        // Assert
        before.Should().BeTrue();
        _way.IsElsewhere.Should().Be(hasStayed);
    }

    // The first may still be shown while the second is asked for
    [Fact]
    public void Given_A_Way_Home_Behind_One_To_Another_Site_The_Page_Is_Not_At_Home_Before_It_Arrives()
    {
        // Act
        Leave("1", Third);
        Leave("2", Home);
        var before = _way.IsAtHome;
        _way.Arrive("2", Home);

        // Assert
        before.Should().BeFalse();
        _way.IsAtHome.Should().BeTrue();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Given_An_Action_That_Leads_Away_The_Page_May_Be_There_Whichever_Is_Told_First(bool isActionFirst)
    {
        // Arrange
        _way.Listen();

        // Act
        if (isActionFirst) _way.Lead($"{Login}#top");
        Leave("1", Login);
        if (!isActionFirst) _way.Lead($"{Login}#top");
        _way.Arrive("1", Login);

        // Assert
        _way.Moves.Should().Be(1);
        _way.IsAtHome.Should().BeTrue();
    }

    [Fact]
    public void Given_A_Redirect_On_An_Actions_Way_Only_The_Site_At_Its_End_Counts()
    {
        // Arrange
        Lead("1", Third, Login);

        // Act
        Leave("2", Third);

        // Assert
        _way.IsAtHome.Should().BeFalse();
    }

    [Fact]
    public void Given_A_Page_That_Is_Home_Again_The_Site_An_Action_Led_To_Counts_No_More()
    {
        // Arrange
        Lead("1", Login);
        Go("2", Home);

        // Act
        Go("3", Login);

        // Assert
        _way.IsAtHome.Should().BeFalse();
    }

    [Fact]
    public void Given_An_Action_That_Is_Over_What_It_Tells_Later_Is_Not_Its_Way()
    {
        // Arrange
        _way.Listen();
        _way.StopListening();

        // Act
        _way.Lead($"{Login}");
        Go("1", Login);

        // Assert
        _way.IsAtHome.Should().BeFalse();
    }

    [Fact]
    public void Given_A_Hold_The_Page_Leaves_For_Another_Site_Only_Behind_It()
    {
        // Arrange
        var hold = _way.Hold();
        _way.Begin("1", Third);

        // Act
        var during = _way.TryLeave("1", Third, out var held);
        var isAtHome = _way.IsAtHome;
        hold.Dispose();
        var behind = _way.TryLeave("1", Third, out _);

        // Assert
        during.Should().BeFalse();
        isAtHome.Should().BeTrue();
        hold.Used.IsCompleted.Should().BeTrue();
        held.IsCompleted.Should().BeTrue();
        behind.Should().BeTrue();
    }

    [Fact]
    public void Given_A_Hold_The_Page_Goes_On_Within_Its_Site_And_Where_An_Action_Leads()
    {
        // Arrange
        using var hold = _way.Hold();
        _way.Listen();
        _way.Lead($"{Login}");

        // Act
        var home = TryLeave("1", new Uri(Home, "/next"));
        var led = TryLeave("2", Login);

        // Assert
        home.Should().BeTrue();
        led.Should().BeTrue();
    }

    private void Lead(string trip, params Uri[] hops)
    {
        _way.Listen();
        _way.Lead(hops[0].AbsoluteUri);

        foreach (var hop in hops)
        {
            Leave(trip, hop);
        }

        _way.Arrive(trip, hops[^1]);
        _way.Forget();
    }

    private void Go(string trip, Uri url)
    {
        Leave(trip, url);
        _way.Arrive(trip, url);
    }

    private void Leave(string trip, Uri url) => TryLeave(trip, url).Should().BeTrue();

    private bool TryLeave(string trip, Uri url)
    {
        _way.Begin(trip, url);
        return _way.TryLeave(trip, url, out _);
    }

    // Home and the third site in turn, since their addresses don't matter
    private List<bool> RefreshInTurn(int times)
    {
        var answers = new List<bool>();

        for (var turn = 1; turn <= times; turn++)
        {
            var next = turn % 2 == 0 ? Home : Third;
            _way.RefreshAtOnce(next.AbsoluteUri);
            answers.Add(_way.MayAskFor(next));
            if (answers[^1]) Go($"refresh {turn}", next);
        }

        return answers;
    }
}
