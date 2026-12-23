using Crawlstone.Components.Words;

namespace Crawlstone.Tests.Components.Words;

public class DurationWordsTests : UnitTestBase
{
    [Theory]
    [InlineData(0, "0 ms")]
    [InlineData(850, "850 ms")]
    [InlineData(1_000, "1 s")]
    [InlineData(1_400, "1.4 s")]
    [InlineData(45_000, "45 s")]
    [InlineData(59_700, "1 min")]
    [InlineData(192_000, "3 min 12 s")]
    [InlineData(7_500_000, "2 h 5 min")]
    [InlineData(93_600_000, "1 d 2 h")]
    public void Given_A_Length_Of_Time_It_Reads_As_A_Person_Says_It(long milliseconds, string words)
    {
        // Act
        var said = DurationWords.Of(milliseconds);

        // Assert
        said.Should().Be(words);
    }
}
