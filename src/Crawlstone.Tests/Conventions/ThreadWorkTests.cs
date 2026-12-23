namespace Crawlstone.Tests.Conventions;

public class ThreadWorkTests : UnitTestBase
{
    private static readonly TimeSpan Limit = TimeSpan.FromMilliseconds(200);

    [Fact]
    public void Given_Work_That_Never_Ends_It_Fails()
    {
        // Arrange
        using var over = new CancellationTokenSource();

        // Act
        var work = () => ThreadWork.Within(Limit, () => SpinUntil(over.Token));

        // Assert
        work.Should().Throw<TimeoutException>();
        over.Cancel();
    }

    [Fact]
    public void Given_Work_That_Waits_For_The_Machine_The_Wait_Does_Not_Count()
    {
        // Arrange
        using var never = new ManualResetEventSlim();

        // Act
        var isSet = ThreadWork.Within(Limit, () => never.Wait(3 * Limit));

        // Assert
        isSet.Should().BeFalse();
    }

    [Fact]
    public void Given_Work_That_Fails_Its_Own_Failure_Comes_Out()
    {
        // Act
        var work = () => ThreadWork.Within<int>(Limit, () => throw new FormatException());

        // Assert
        work.Should().Throw<FormatException>();
    }

    private static bool SpinUntil(CancellationToken over)
    {
        while (!over.IsCancellationRequested)
        {
        }

        return true;
    }
}
