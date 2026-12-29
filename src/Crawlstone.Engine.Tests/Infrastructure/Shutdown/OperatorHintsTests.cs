using Crawlstone.Engine.Infrastructure.Shutdown;

namespace Crawlstone.Engine.Tests.Infrastructure.Shutdown;

public class OperatorHintsTests : UnitTestBase
{
    private const long Gigabyte = 1024L * 1024 * 1024;

    [Theory]
    [InlineData(1.5, true)]
    [InlineData(3, false)]
    public void Given_Less_Than_The_Least_Memory_It_Is_Short(double gigabytes, bool isShort)
    {
        // Act
        var result = OperatorHints.IsShort((long)(gigabytes * Gigabyte));

        // Assert
        result.Should().Be(isShort);
    }
}
