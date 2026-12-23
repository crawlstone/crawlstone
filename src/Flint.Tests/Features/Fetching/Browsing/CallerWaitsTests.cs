using Flint.Features.Fetching;
using Flint.Features.Fetching.Browsing;

namespace Flint.Tests.Features.Fetching.Browsing;

public class CallerWaitsTests : UnitTestBase
{
    private static readonly PageAction[] Actions =
    [
        new WaitAction { Milliseconds = 1_000 },
        new ClickAction { Selector = "#more" },
        new WaitAction { Milliseconds = 2_000 },
        new ScrapeAction()
    ];

    [Fact]
    public void Given_A_Request_All_Its_Waits_Count()
    {
        // Arrange
        var needs = FetchNeeds.Plain with
        {
            Actions = Actions,
            Wait = TimeSpan.FromSeconds(4)
        };

        // Act
        var waits = CallerWaits.Of(needs);

        // Assert
        waits.Should().Be(new CallerWaits(HasSelector: true, TimeSpan.FromSeconds(7)));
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
