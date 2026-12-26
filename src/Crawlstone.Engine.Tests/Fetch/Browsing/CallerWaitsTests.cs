using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Browsing;
using Crawlstone.Engine.Fetch.Requests;

namespace Crawlstone.Engine.Tests.Fetch.Browsing;

public class CallerWaitsTests : UnitTestBase
{
    private static readonly PageAction[] Actions =
    [
        new WaitAction { Milliseconds = 1_000 },
        new ClickAction { Selector = "#more" },
        new WaitAction { Milliseconds = 2_000 },
        new ScrapeAction()
    ];

    [Theory]
    [InlineData(null, false)]
    [InlineData("#more", true)]
    public void Given_A_Request_Its_Own_Wait_And_Element_Count(string? selector, bool hasSelector)
    {
        // Arrange
        var needs = FetchNeeds.Plain with
        {
            Actions = Actions,
            WaitSelector = selector,
            Wait = TimeSpan.FromSeconds(4)
        };

        // Act
        var waits = CallerWaits.Of(needs);

        // Assert
        waits.Should().Be(new CallerWaits(hasSelector, TimeSpan.FromSeconds(4)));
    }

    [Fact]
    public void Given_Actions_All_Their_Waits_Count()
    {
        // Act
        var waits = CallerWaits.Of(Actions);

        // Assert
        waits.Should().Be(new CallerWaits(HasSelector: true, TimeSpan.FromSeconds(3)));
    }

    [Theory]
    [InlineData(0, true, 2)]
    [InlineData(1, true, 2)]
    [InlineData(2, false, 0)]
    [InlineData(3, false, 0)]
    public void Given_An_Action_That_Begins_Its_Element_Still_Counts_And_Its_Time_Does_Not(
        int index, bool hasSelector, int seconds)
    {
        // Act
        var waits = CallerWaits.From(Actions, index);

        // Assert
        waits.Should().Be(new CallerWaits(hasSelector, TimeSpan.FromSeconds(seconds)));
    }
}
