using Crawlstone.Engine.Features.Activity;
using Crawlstone.Engine.Tests.Features.Activity.Support;

namespace Crawlstone.Engine.Tests.Features.Activity;

public class RequestQueueTests : UnitTestBase
{
    private readonly RequestQueue _queue = new();

    [Fact]
    public void Given_A_Full_Queue_A_Request_Goes_On_And_Its_Record_Is_Counted()
    {
        // Arrange
        foreach (var number in Enumerable.Range(0, RequestQueue.Capacity))
        {
            _queue.Add(RequestRecords.Numbered(number));
        }

        // Act
        _queue.Add(RequestRecords.Numbered(RequestQueue.Capacity));

        // Assert
        _queue.Count.Should().Be(RequestQueue.Capacity);
        _queue.TakeDropped().Should().Be(1);
        _queue.TakeDropped().Should().Be(0);
    }

    [Fact]
    public void Takes_The_Oldest_First()
    {
        // Arrange
        _queue.Add(RequestRecords.Numbered(1));
        _queue.Add(RequestRecords.Numbered(2));
        _queue.Add(RequestRecords.Numbered(3));

        // Act
        var taken = _queue.Take(2);

        // Assert
        taken.Should().Equal(RequestRecords.Numbered(1), RequestRecords.Numbered(2));
        _queue.Count.Should().Be(1);
    }
}
