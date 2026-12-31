using System.Diagnostics;
using Crawlstone.Engine.Infrastructure.Telemetry;

namespace Crawlstone.Engine.Tests.Infrastructure.Telemetry;

public class IdleSpansTests : UnitTestBase
{
    [Theory]
    [InlineData("Npgsql")]
    [InlineData("Marten")]
    public void Given_A_Query_That_Nothing_Asked_For_It_Is_Not_Exported(string source)
    {
        // Arrange
        using var query = Start(source);

        // Act
        new IdleSpans().OnEnd(query);

        // Assert
        query.Recorded.Should().BeFalse();
    }

    [Fact]
    public void Given_A_Query_Below_Another_That_Nothing_Asked_For_It_Is_Not_Exported()
    {
        // Arrange
        using var outer = Start("Marten");
        using var query = Start("Npgsql");

        // Act
        new IdleSpans().OnEnd(query);

        // Assert
        query.Recorded.Should().BeFalse();
    }

    [Fact]
    public void Given_A_Query_Of_A_Request_It_Is_Exported()
    {
        // Arrange
        using var request = Start("Microsoft.AspNetCore");
        using var query = Start("Npgsql");

        // Act
        new IdleSpans().OnEnd(query);

        // Assert
        query.Recorded.Should().BeTrue();
    }

    [Fact]
    public void Given_A_Query_Whose_Parent_Is_In_Another_Process_It_Is_Exported()
    {
        // Arrange
        using var query = Start("Npgsql", parentId: "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01");

        // Act
        new IdleSpans().OnEnd(query);

        // Assert
        query.Recorded.Should().BeTrue();
    }

    private static System.Diagnostics.Activity Start(string sourceName, string? parentId = null)
    {
        using var source = new ActivitySource(sourceName);
        using var listener = new ActivityListener
        {
            ShouldListenTo = candidate => ReferenceEquals(candidate, source),
            Sample = (ref _) => ActivitySamplingResult.AllDataAndRecorded
        };

        ActivitySource.AddActivityListener(listener);
        return source.StartActivity("query", ActivityKind.Client, parentId)!;
    }
}
