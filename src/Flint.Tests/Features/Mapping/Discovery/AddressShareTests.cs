using Flint.Features.Mapping.Discovery;

namespace Flint.Tests.Features.Mapping.Discovery;

public class AddressShareTests : UnitTestBase
{
    // Twenty characters
    private static readonly Uri Address = new("https://a.example/ab");

    [Fact]
    public void Given_A_Share_That_Is_Used_Up_It_Says_So_And_Takes_No_More()
    {
        // Arrange
        using var share = new AddressShare(new AddressRoom(most: 1_000), most: 30);

        // Act
        share.TryTake(Address);
        var isUsedByOne = share.IsUsed;
        share.TryTake(Address);
        var third = share.TryTake(Address);

        // Assert
        isUsedByOne.Should().BeFalse();
        share.IsUsed.Should().BeTrue();
        third.Should().BeFalse();
    }

    [Fact]
    public void Given_Another_Map_That_Fills_The_Room_There_Is_None_Until_It_Ends()
    {
        // Arrange
        var room = new AddressRoom(most: 30);
        var other = new AddressShare(room, most: 1_000);
        other.TryTake(Address);

        // Act
        using var early = new AddressShare(room, most: 1_000);
        var before = early.TryTake(Address);
        other.Dispose();
        using var late = new AddressShare(room, most: 1_000);
        var after = late.TryTake(Address);

        // Assert
        before.Should().BeFalse();
        early.IsUsed.Should().BeTrue();
        after.Should().BeTrue();
    }
}
