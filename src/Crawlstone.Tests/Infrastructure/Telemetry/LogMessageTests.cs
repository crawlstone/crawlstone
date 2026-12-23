using System.Text.RegularExpressions;
using Crawlstone.Tests.Conventions.Support;

namespace Crawlstone.Tests.Infrastructure.Telemetry;

public partial class LogMessageTests : UnitTestBase
{
    [Fact]
    public void No_Log_Message_Has_A_Place_For_A_Site()
    {
        // Act
        var messages = SourceFiles.Production
            .SelectMany(SourceFiles.Lines)
            .Where(line => !line.Contains("$\"") && Place().IsMatch(line));

        // Assert
        messages.Should().BeEmpty();
    }

    // In a text that is not interpolated only a log message has places
    [GeneratedRegex(@"""[^""]*\{(Host|Url|Uri|Address|Site|Target|Query)\}")]
    private static partial Regex Place();
}
