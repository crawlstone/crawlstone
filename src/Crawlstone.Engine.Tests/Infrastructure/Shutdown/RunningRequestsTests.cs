using Crawlstone.Engine.Infrastructure.Shutdown;

namespace Crawlstone.Engine.Tests.Infrastructure.Shutdown;

public class RunningRequestsTests : UnitTestBase
{
    private readonly RunningRequests _requests = new();

    [Fact]
    public void Given_No_Request_The_Drain_Ends_At_Once()
    {
        // Act
        var drain = _requests.DrainAsync();

        // Assert
        drain.IsCompleted.Should().BeTrue();
    }

    [Fact]
    public async Task Given_Requests_Under_Way_The_Drain_Ends_With_The_Last()
    {
        // Arrange
        var first = _requests.TryBegin()!;
        var second = _requests.TryBegin()!;

        // Act
        var drain = _requests.DrainAsync();
        first.Dispose();
        first.Dispose();
        var endedEarly = drain.IsCompleted;
        second.Dispose();

        // Assert
        endedEarly.Should().BeFalse();
        await drain.WaitAsync(Ct);
    }

    [Fact]
    public void Given_A_Drain_No_Further_Request_Is_Counted()
    {
        // Arrange
        _requests.DrainAsync();

        // Act
        var request = _requests.TryBegin();

        // Assert
        request.Should().BeNull();
    }
}
