using Crawlstone.Engine.Fetch.Chrome;

namespace Crawlstone.Engine.Tests.Fetch.Chrome;

public class PagePlacesTests : UnitTestBase
{
    private int _capacity = 1;

    private PagePlaces Places => field ??= new PagePlaces(() => _capacity);

    [Fact]
    public async Task Given_No_Free_Place_The_First_To_Come_Gets_The_Next_One()
    {
        // Arrange
        await Places.EnterAsync(Ct);
        var first = Places.EnterAsync(Ct);
        var second = Places.EnterAsync(Ct);

        // Act
        Places.Leave();
        await first.WaitAsync(Ct);

        // Assert
        Places.Taken.Should().Be(1);
        second.IsCompleted.Should().BeFalse();
    }

    [Fact]
    public async Task Given_One_Who_Gave_Up_The_Next_One_Moves_Up()
    {
        // Arrange
        using var impatient = new CancellationTokenSource();
        await Places.EnterAsync(Ct);
        var first = Places.EnterAsync(impatient.Token);
        var second = Places.EnterAsync(Ct);

        // Act
        await impatient.CancelAsync();
        Places.Leave();
        await second.WaitAsync(Ct);
        var giveUp = () => first;

        // Assert
        await giveUp.Should().ThrowAsync<OperationCanceledException>();
        Places.Waiting.Should().Be(0);
    }

    [Fact]
    public async Task Given_A_Higher_Limit_Those_Who_Wait_Come_In()
    {
        // Arrange
        await Places.EnterAsync(Ct);
        var second = Places.EnterAsync(Ct);

        // Act
        _capacity = 2;
        Places.Refresh();
        await second.WaitAsync(Ct);

        // Assert
        Places.Taken.Should().Be(2);
    }

    [Fact]
    public async Task Given_A_Lower_Limit_Nobody_Comes_In_Until_Enough_Have_Left()
    {
        // Arrange
        _capacity = 2;
        await Places.EnterAsync(Ct);
        await Places.EnterAsync(Ct);
        var third = Places.EnterAsync(Ct);

        // Act
        _capacity = 1;
        Places.Leave();
        var isEarly = third.IsCompleted;
        Places.Leave();
        await third.WaitAsync(Ct);

        // Assert
        isEarly.Should().BeFalse();
        Places.Taken.Should().Be(1);
    }

    [Fact]
    public async Task Given_An_Owner_Who_Holds_Places_One_Who_Holds_None_Comes_First()
    {
        // Arrange
        var (busy, other) = (new Guid(1, 0, 0, new byte[8]), new Guid(2, 0, 0, new byte[8]));
        _capacity = 2;
        await Places.EnterAsync(Ct, busy);
        await Places.EnterAsync(Ct, busy);
        var next = Places.EnterAsync(Ct, busy);
        var late = Places.EnterAsync(Ct, other);

        // Act
        Places.Leave(busy);
        await late.WaitAsync(Ct);
        var isEarly = next.IsCompleted;
        Places.Leave(busy);
        await next.WaitAsync(Ct);

        // Assert
        isEarly.Should().BeFalse();
        Places.Taken.Should().Be(2);
    }
}
