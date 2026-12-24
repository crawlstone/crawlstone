using Crawlstone.Engine.Features.Content;

namespace Crawlstone.Engine.Tests.Features.Content;

public class ContentLimitsOptionsTests : UnitTestBase
{
    [Theory]
    [InlineData(4, 1, 1)]
    [InlineData(4, 5, 2)]
    [InlineData(4, 64, 4)]
    [InlineData(1_000, 4_000, 256)]
    public void Given_A_Machine_It_Reads_One_Document_For_Each_Core_And_Two_Gigabytes(
        int processors, long gigabytes, int parallel)
    {
        // Act
        var actual = ContentLimitsOptions.ParallelIn(processors, gigabytes * 1024 * 1024 * 1024);

        // Assert
        actual.Should().Be(parallel);
    }
}
