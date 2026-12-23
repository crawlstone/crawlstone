namespace Crawlstone.Tests.Testing.Conventions;

// The drawn numbers are written down: a seed that holds a path or a date draws others elsewhere
public class TestFakerTests : UnitTestBase
{
    private static readonly Dictionary<double, int> OfEachRow = new()
    {
        [1.5] = 377_563,
        [2.5] = 585_524
    };

    private static int Drawn => TestFaker.ForCurrentTest().Random.Int(0, 999_999);

    [Fact]
    public void Given_Any_Folder_A_Test_Draws_The_Same()
    {
        // Act
        var drawn = Drawn;

        // Assert
        drawn.Should().Be(655_737);
    }

    [Theory]
    [InlineData(1.5)]
    [InlineData(2.5)]
    public void Given_Any_Folder_Each_Row_Draws_Its_Own(double row)
    {
        // Act
        var drawn = Drawn;

        // Assert
        drawn.Should().Be(OfEachRow[row]);
    }
}
