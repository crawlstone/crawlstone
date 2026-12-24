using Crawlstone.Engine.Features.Mapping.Discovery;

namespace Crawlstone.Engine.Tests.Features.Mapping.Discovery;

public class AddressShareTests : UnitTestBase
{
    // Twenty characters, so 120 with the rest of a link
    private static readonly Uri Address = new("https://a.example/ab");

    [Fact]
    public void Given_A_Share_That_Is_Used_Up_It_Takes_Only_Pages_It_Knows()
    {
        // Arrange
        using var share = new AddressShare(new AddressRoom(most: 10_000), most: 200);

        // Act
        var first = share.TryTake("1", Address);
        var known = share.TryTake("1", Address);
        var isUsedByOne = share.IsUsed;
        var second = share.TryTake("2", Address);
        var knownLater = share.TryTake("1", Address);

        // Assert
        first.Should().BeTrue();
        known.Should().BeTrue();
        isUsedByOne.Should().BeFalse();
        second.Should().BeFalse();
        knownLater.Should().BeTrue();
        share.IsUsed.Should().BeTrue();
        share.IsCrowdedOut.Should().BeFalse();
    }

    [Fact]
    public void Given_Another_Map_That_Fills_The_Room_There_Is_None_Until_It_Ends()
    {
        // Arrange
        var room = new AddressRoom(most: 200);
        var other = new AddressShare(room, most: 10_000);
        other.TryTake("1", Address);

        // Act
        using var early = new AddressShare(room, most: 10_000);
        var before = early.TryTake("1", Address);
        other.Dispose();
        using var late = new AddressShare(room, most: 10_000);
        var after = late.TryTake("1", Address);

        // Assert
        before.Should().BeFalse();
        early.IsCrowdedOut.Should().BeTrue();
        after.Should().BeTrue();
    }
}
